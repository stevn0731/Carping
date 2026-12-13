using System.Collections.Generic;
using UnityEngine;

namespace NatureGame
{
    [CreateAssetMenu(menuName = "Game/Road Settings", fileName = "RoadSettings")]
    public class RoadSettings : ScriptableObject
    {
        [SerializeField] TownSettings towns;
        [SerializeField] TerrainSettings terrain;

        [Header("Network")]
        [Tooltip("Towns farther apart than this are never connected directly (m)")]
        [SerializeField] float maxLinkLength = 90000f;
        
        [Header("Path (A*)")]
        [Tooltip("Grid cell size for path finding (m). Smaller = more detail, slower")]
        [SerializeField] float pathCellSize = 250f;
        [Tooltip("How far the road may wander: 1.5 = up to 50% longer than a straight line")]
        [SerializeField] float corridor = 1.5f;
        [Tooltip("Cost of steep ground. A 10% grade costs (1 + gradeCost * 0.01) times more")]
        [SerializeField] float gradeCost = 600f;
        [Tooltip("Extra cost for water, per meter")]
        [SerializeField] float waterCost = 30f;
        [Tooltip("Give up after searching this many cells and use a straight line")]
        [SerializeField] int maxSearchCells = 300000;

        [Header("Path Smoothing")]
        [Tooltip("Keep one grid point out of this many")]
        [SerializeField] int simplifyStep = 2;
        [Tooltip("Corner cutting passes")]
        [SerializeField] int smoothPasses = 2;

        [Header("Road Shape")]
        [Tooltip("Half of the road width (m)")]
        [SerializeField] float halfWidth = 4f;
        [Tooltip("Slope from the road edge back to the natural ground (m)")]
        [SerializeField] float shoulder = 12f;
        [Tooltip("Road height is averaged over this many points on each side (about 125 m apart)")]
        [SerializeField] int heightSmoothing = 6;
        [Tooltip("The road stays at least this high above the sea (m)")]
        [SerializeField] float minHeightAboveSea = 0.5f;
        [Tooltip("The road may cut at most this deep into the ground (m)")]
        [SerializeField] float maxCut = 3f;
        [Tooltip("The road may sit at most this high above the ground (m)")]
        [SerializeField] float maxFill = 2f;
        [SerializeField] Color roadColor = new Color(0.25f, 0.25f, 0.27f);

        [Header("Lookup")]
        [Tooltip("Road pieces are sorted into grid cells of this size (m)")]
        [SerializeField] float lookupCellSize = 128f;
        [Tooltip("Roads are prepared one region at a time (m)")]
        [SerializeField] float regionSize = 8000f;

        struct RoadSegment
        {
            public Vector2 a, b;
            public float heightA, heightB;
        }

        static readonly Vector2Int[] Directions =
        {
            new(1, 0), new(-1, 0), new(0, 1), new(0, -1),
            new(1, 1), new(1, -1), new(-1, 1), new(-1, -1)
        };

        readonly Dictionary<(Vector2Int, Vector2Int), List<Vector2>> pathCache = new();
        readonly MinHeap<Vector2Int> open = new();
        readonly Dictionary<Vector2Int, float> costSoFar = new();
        readonly Dictionary<Vector2Int, Vector2Int> cameFrom = new();
        readonly Dictionary<Vector2Int, float> heightCache = new();
        readonly HashSet<Vector2Int> closed = new();

        readonly Dictionary<Vector2Int, List<Town>> linkCache = new();
        readonly Dictionary<Vector2Int, List<RoadSegment>> lookup = new();
        readonly HashSet<Vector2Int> preparedRegions = new();
        readonly HashSet<(Vector2Int, Vector2Int)> registeredRoads = new();
        readonly List<Town> regionTowns = new();

        public Color RoadColor => roadColor;
        float Influence => halfWidth + shoulder;

        void OnValidate() => ClearCache();

        public void ClearCache()
        {
            linkCache.Clear();
            pathCache.Clear();
            lookup.Clear();
            preparedRegions.Clear();
            registeredRoads.Clear();
        }

        // ---------- Final ground height (nature + towns + roads) ----------

        public float GetGroundHeight(float worldX, float worldZ)
        {
            float ground = towns.GetGroundHeight(worldX, worldZ);
            if (!FindNearestRoad(new Vector2(worldX, worldZ), out float distance, out float roadHeight))
                return ground;

            float edge = Mathf.InverseLerp(halfWidth, Influence, distance);
            return Mathf.Lerp(roadHeight, ground, Mathf.SmoothStep(0f, 1f, edge));
        }

        public float GetRoadAmount(float worldX, float worldZ)
        {
            if (!FindNearestRoad(new Vector2(worldX, worldZ), out float distance, out _)) return 0f;
            return 1f - Mathf.InverseLerp(halfWidth - 0.5f, halfWidth + 0.5f, distance);
        }

        bool FindNearestRoad(Vector2 p, out float distance, out float roadHeight)
        {
            PrepareRegion(p);
            distance = float.MaxValue;
            roadHeight = 0f;
            if (!lookup.TryGetValue(LookupCell(p), out List<RoadSegment> list)) return false;

            foreach (RoadSegment s in list)
            {
                Vector2 ab = s.b - s.a;
                float lengthSq = ab.sqrMagnitude;
                float t = lengthSq > 0f ? Mathf.Clamp01(Vector2.Dot(p - s.a, ab) / lengthSq) : 0f;
                float d = Vector2.Distance(p, s.a + ab * t);
                if (d < distance)
                {
                    distance = d;
                    roadHeight = Mathf.Lerp(s.heightA, s.heightB, t);
                }
            }
            return distance < Influence;
        }

        // ---------- Sorting roads into the lookup grid ----------

        void PrepareRegion(Vector2 point)
        {
            var region = new Vector2Int(Mathf.FloorToInt(point.x / regionSize), Mathf.FloorToInt(point.y / regionSize));
            if (!preparedRegions.Add(region)) return;

            Vector2 center = ((Vector2)region + Vector2.one * 0.5f) * regionSize;
            towns.GetTownsNear(center, maxLinkLength * corridor, regionTowns);

            foreach (Town a in regionTowns)
            {
                foreach (Town b in GetLinks(a))
                {
                    float length = Vector2.Distance(a.position, b.position);
                    float viaCenter = Vector2.Distance(center, a.position) + Vector2.Distance(center, b.position);
                    if (viaCenter > length * corridor + regionSize * 2f) continue;
                    RegisterRoad(a, b);
                }
            }
        }

        void RegisterRoad(Town a, Town b)
        {
            if (IsAfter(Key(a.position), Key(b.position))) (a, b) = (b, a);
            if (!registeredRoads.Add((Key(a.position), Key(b.position)))) return;

            List<Vector2> path = GetRoadPath(a, b);
            float[] heights = BuildProfile(path);

            for (int i = 0; i < path.Count - 1; i++)
            {
                AddToLookup(new RoadSegment
                {
                    a = path[i], b = path[i + 1],
                    heightA = heights[i], heightB = heights[i + 1]
                });
            }
        }

        float[] BuildProfile(List<Vector2> path)
        {
            int n = path.Count;
            var raw = new float[n];
            for (int i = 0; i < n; i++)
                raw[i] = Mathf.Max(towns.GetGroundHeight(path[i].x, path[i].y), terrain.SeaLevel + minHeightAboveSea);

            var result = new float[n];
            for (int i = 0; i < n; i++)
            {
                int w = Mathf.Min(heightSmoothing, Mathf.Min(i, n - 1 - i));
                float sum = 0f;
                for (int j = i - w; j <= i + w; j++) sum += raw[j];
                float average = sum / (2 * w + 1);
                result[i] = Mathf.Clamp(average, raw[i] - maxCut, raw[i] + maxFill);
            }
            return result;
        }

        void AddToLookup(RoadSegment s)
        {
            Vector2 pad = Vector2.one * Influence;
            Vector2Int min = LookupCell(Vector2.Min(s.a, s.b) - pad);
            Vector2Int max = LookupCell(Vector2.Max(s.a, s.b) + pad);

            for (int x = min.x; x <= max.x; x++)
            {
                for (int y = min.y; y <= max.y; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!lookup.TryGetValue(cell, out List<RoadSegment> list))
                    {
                        list = new List<RoadSegment>();
                        lookup[cell] = list;
                    }
                    list.Add(s);
                }
            }
        }

        Vector2Int LookupCell(Vector2 p) =>
            new(Mathf.FloorToInt(p.x / lookupCellSize), Mathf.FloorToInt(p.y / lookupCellSize));

        // ---------- Network and paths ----------

        public List<Town> GetLinks(Town town)
        {
            if (linkCache.TryGetValue(Key(town.position), out List<Town> cached)) return cached;

            var candidates = new List<Town>();
            towns.GetTownsNear(town.position, maxLinkLength, candidates);

            var links = new List<Town>();
            foreach (Town other in candidates)
            {
                if (other.position == town.position) continue;
                if (IsLinked(town, other, candidates)) links.Add(other);
            }

            linkCache[Key(town.position)] = links;
            return links;
        }

        public List<Vector2> GetRoadPath(Town a, Town b)
        {
            if (IsAfter(Key(a.position), Key(b.position))) (a, b) = (b, a);
            var key = (Key(a.position), Key(b.position));
            if (pathCache.TryGetValue(key, out List<Vector2> cached)) return cached;

            var watch = System.Diagnostics.Stopwatch.StartNew();
            List<Vector2> grid = FindPath(a.position, b.position, out int searched);
            List<Vector2> path = Smooth(grid, a.position, b.position);
            Debug.Log($"[Roads] {Vector2.Distance(a.position, b.position) / 1000f:F0} km road {key.Item1} -> {key.Item2}: " +
                      $"{searched} cells searched, {watch.ElapsedMilliseconds} ms");

            pathCache[key] = path;
            return path;
        }

        static bool IsAfter(Vector2 p, Vector2 q) => p.x > q.x || (p.x == q.x && p.y > q.y);

        static Vector2Int Key(Vector2 p) => new(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y));

        List<Vector2> FindPath(Vector2 from, Vector2 to, out int searched)
        {
            open.Clear();
            costSoFar.Clear();
            cameFrom.Clear();
            heightCache.Clear();
            closed.Clear();

            Vector2Int start = ToCell(from);
            Vector2Int goal = ToCell(to);
            float limit = Vector2.Distance(from, to) * corridor + pathCellSize * 2f;

            costSoFar[start] = 0f;
            open.Push(start, Heuristic(start, goal));
            searched = 0;

            while (open.Count > 0)
            {
                Vector2Int current = open.Pop();
                if (current == goal) return BuildPath(start, goal);
                if (!closed.Add(current)) continue;
                if (++searched > maxSearchCells) break;

                foreach (Vector2Int dir in Directions)
                {
                    Vector2Int next = current + dir;
                    if (closed.Contains(next)) continue;

                    Vector2 p = ToWorld(next);
                    if (Vector2.Distance(p, from) + Vector2.Distance(p, to) > limit) continue;

                    float cost = costSoFar[current] + StepCost(current, next);
                    if (costSoFar.TryGetValue(next, out float old) && old <= cost) continue;

                    costSoFar[next] = cost;
                    cameFrom[next] = current;
                    open.Push(next, cost + Heuristic(next, goal));
                }
            }

            Debug.LogWarning("[Roads] Path not found, using a straight line");
            return new List<Vector2> { from, to };
        }

        float StepCost(Vector2Int from, Vector2Int to)
        {
            float length = ((Vector2)(to - from)).magnitude * pathCellSize;
            float h0 = HeightAt(from);
            float h1 = HeightAt(to);
            float grade = Mathf.Abs(h1 - h0) / length;

            float cost = length * (1f + gradeCost * grade * grade);
            if (h1 < terrain.SeaLevel + 0.5f) cost += length * waterCost;
            return cost;
        }

        float HeightAt(Vector2Int cell)
        {
            if (heightCache.TryGetValue(cell, out float h)) return h;
            Vector2 p = ToWorld(cell);
            h = terrain.GetHeight(p.x, p.y);
            heightCache[cell] = h;
            return h;
        }

        float Heuristic(Vector2Int a, Vector2Int b) => ((Vector2)(b - a)).magnitude * pathCellSize;

        Vector2Int ToCell(Vector2 p) =>
            new(Mathf.RoundToInt(p.x / pathCellSize), Mathf.RoundToInt(p.y / pathCellSize));

        Vector2 ToWorld(Vector2Int cell) => (Vector2)cell * pathCellSize;

        List<Vector2> BuildPath(Vector2Int start, Vector2Int goal)
        {
            var path = new List<Vector2>();
            Vector2Int cell = goal;
            path.Add(ToWorld(cell));

            while (cell != start)
            {
                cell = cameFrom[cell];
                path.Add(ToWorld(cell));
            }

            path.Reverse();
            return path;
        }

        List<Vector2> Smooth(List<Vector2> grid, Vector2 from, Vector2 to)
        {
            var points = new List<Vector2> { from };
            for (int i = simplifyStep; i < grid.Count - 1; i += simplifyStep)
                points.Add(grid[i]);
            points.Add(to);

            for (int pass = 0; pass < smoothPasses; pass++)
                points = CutCorners(points);

            return points;
        }

        static List<Vector2> CutCorners(List<Vector2> points)
        {
            var result = new List<Vector2> { points[0] };
            for (int i = 0; i < points.Count - 1; i++)
            {
                result.Add(Vector2.Lerp(points[i], points[i + 1], 0.25f));
                result.Add(Vector2.Lerp(points[i], points[i + 1], 0.75f));
            }
            result.Add(points[points.Count - 1]);
            return result;
        }

        bool IsLinked(Town a, Town b, List<Town> candidates)
        {
            float ab = Vector2.Distance(a.position, b.position);
            if (ab > maxLinkLength) return false;

            foreach (Town c in candidates)
            {
                if (c.position == a.position || c.position == b.position) continue;

                float ac = Vector2.Distance(a.position, c.position);
                float bc = Vector2.Distance(b.position, c.position);
                if (ac < ab && bc < ab) return false;
            }
            return true;
        }
    }
}