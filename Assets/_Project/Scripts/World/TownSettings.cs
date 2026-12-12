using System.Collections.Generic;
using UnityEngine;

namespace NatureGame
{
    [CreateAssetMenu(menuName = "Game/Town Settings", fileName = "TownSettings")]
    public class TownSettings : ScriptableObject
    {
        [SerializeField] TerrainSettings terrain;

        [Header("Big Towns")]
        [Tooltip("One big town per cell of this size (m)")]
        [SerializeField] float bigCellSize = 110000f;
        [Tooltip("How far it can move from the cell center (part of the cell)")]
        [Range(0f, 0.5f)] [SerializeField] float bigJitter = 0.3f;

        [Header("Towns")]
        [Tooltip("One town candidate per cell of this size (m)")]
        [SerializeField] float cellSize = 45000f;
        [Range(0f, 0.5f)] [SerializeField] float jitter = 0.45f;
        [Tooltip("Towns closer than this are removed (m)")]
        [SerializeField] float minDistance = 30000f;
        [Tooltip("Tries to find land when the spot is in the sea")]
        [SerializeField] int landTries = 8;

        [Header("Town chance by biome (otherwise a gas station)")]
        [Range(0f, 1f)] [SerializeField] float grasslandChance = 0.6f;
        [Range(0f, 1f)] [SerializeField] float beachChance = 0.45f;
        [Range(0f, 1f)] [SerializeField] float forestChance = 0.35f;
        [Range(0f, 1f)] [SerializeField] float desertChance = 0.15f;

        [Header("Near big rivers")]
        [Tooltip("Big river value counted as near (0.02 = about 600m)")]
        [SerializeField] float riverNear = 0.02f;
        [SerializeField] float riverChanceBonus = 1.8f;
        [SerializeField] float riverMediumBonus = 2f;

        [Header("Size")]
        [Tooltip("Distance to the nearest big town (km) → chance of a medium town")]
        [SerializeField] AnimationCurve mediumChanceByDistance = new AnimationCurve(
            new Keyframe(0f, 0f),
            new Keyframe(40f, 0.1f),
            new Keyframe(80f, 0.4f),
            new Keyframe(120f, 0.6f));
        
        [Header("Start Town")]
        [Tooltip("The player starts here. A small town is always placed here (or on the nearest land)")]
        [SerializeField] Vector2 startPosition = Vector2.zero;
        [Tooltip("How far to search for land if the start is in the water (m)")]
        [SerializeField] float startSearchRadius = 20000f;

        [Header("Layouts (placeholder)")]
        [SerializeField] TownLayout gasStationLayout = new TownLayout
            { flatRadius = 50f, blendWidth = 80f, buildings = 2, buildingSpread = 25f, maxBuildingHeight = 5f };
        [SerializeField] TownLayout smallLayout = new TownLayout
            { flatRadius = 150f, blendWidth = 150f, buildings = 8, buildingSpread = 110f, maxBuildingHeight = 8f };
        [SerializeField] TownLayout mediumLayout = new TownLayout
            { flatRadius = 300f, blendWidth = 200f, buildings = 20, buildingSpread = 240f, maxBuildingHeight = 14f };
        [SerializeField] TownLayout largeLayout = new TownLayout
            { flatRadius = 600f, blendWidth = 300f, buildings = 45, buildingSpread = 500f, maxBuildingHeight = 30f };

        readonly Dictionary<Vector2Int, Town?> bigCache = new();
        readonly Dictionary<Vector2Int, Town?> candidateCache = new();
        readonly Dictionary<Vector2Int, Town?> townCache = new();
        Town? startTown;
        
        void OnValidate() => ClearCache();

        public void ClearCache()
        {
            bigCache.Clear();
            candidateCache.Clear();
            townCache.Clear();
            startTown = null;
        }

        static Vector2Int WorldToCell(Vector2 position, float size)
        {
            return new Vector2Int(Mathf.FloorToInt(position.x / size),
                Mathf.FloorToInt(position.y / size));
        }

        static Vector2 CellCenter(Vector2Int cell, float size)
        {
            return new Vector2(cell.x + 0.5f, cell.y + 0.5f) * size;
        }

        int CellSeed(Vector2Int cell, int salt)
        {
            unchecked
            {
                int h = terrain.Seed * 486187739;
                h = (h ^ cell.x) * 16777619;
                h = (h ^ cell.y) * 16777619;
                h = (h ^ salt) * 16777619;
                return h;
            }
        }
        
        bool TryFindLand(Vector2 center, float size, float jit, System.Random random,
            out Vector2 position, out float height)
        {
            for (int i = 0; i < landTries; i++)
            {
                float dx = (float)(random.NextDouble() * 2 - 1) * jit * size;
                float dz = (float)(random.NextDouble() * 2 - 1) * jit * size;
                position = center + new Vector2(dx, dz);
                height = terrain.GetHeight(position.x, position.y);
                if (height > terrain.SeaLevel + 1f) return true;
            }
            position = default;
            height = 0f;
            return false;
        }

        float BiomeChance(Biome biome) => biome switch
        {
            Biome.Grassland => grasslandChance,
            Biome.Beach => beachChance,
            Biome.Forest => forestChance,
            Biome.Desert => desertChance,
            _ => 0f
        };

        public Town StartTown
        {
            get
            {
                if (!startTown.HasValue) startTown = FindStartTown();
                return startTown.Value;
            }
        }

        Vector2Int StartCell => WorldToCell(StartTown.position, cellSize);

        Town FindStartTown()
        {
            for (float r = 0f; r <= startSearchRadius; r += 500f)
            {
                int steps = r == 0f ? 1 : 16;
                for (int i = 0; i < steps; i++)
                {
                    float angle = i * Mathf.PI * 2f / steps;
                    Vector2 p = startPosition + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
                    float h = terrain.GetHeight(p.x, p.y);
                    if (h > terrain.SeaLevel + 1f)
                    {
                        return new Town
                        {
                            position = p,
                            size = TownSize.Small,
                            biome = terrain.GetBiome(p.x, p.y, h),
                            priority = 3f,
                            height = h
                        };
                    }
                }
            }

            Debug.LogWarning("[TownSettings] No land found near the start position");
            float h0 = Mathf.Max(terrain.GetHeight(startPosition.x, startPosition.y), terrain.SeaLevel + 1f);
            return new Town { position = startPosition, size = TownSize.Small, priority = 3f, height = h0 };
        }
        
        public Town? GetBigTown(Vector2Int cell)
        {
            if (bigCache.TryGetValue(cell, out Town? cached)) return cached;

            Town? result = null;
            var random = new System.Random(CellSeed(cell, 1));
            if (TryFindLand(CellCenter(cell, bigCellSize), bigCellSize, bigJitter, random,
                    out Vector2 pos, out float height))
            {
                result = new Town
                {
                    height=height,
                    position = pos,
                    size = TownSize.Large,
                    biome = terrain.GetBiome(pos.x, pos.y, height),
                    priority = 2f
                };
            }

            if (result.HasValue && Vector2.Distance(result.Value.position, StartTown.position) < minDistance)
                result = null;

            bigCache[cell] = result;
            return result;
        }

        public float DistanceToBigTown(Vector2 position)
        {
            Vector2Int center = WorldToCell(position, bigCellSize);
            float best = float.MaxValue;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    Town? big = GetBigTown(center + new Vector2Int(x, z));
                    if (big.HasValue)
                        best = Mathf.Min(best, Vector2.Distance(position, big.Value.position));
                }
            }
            return best;
        }
        
        Town? GetCandidate(Vector2Int cell)
        {
            if (cell == StartCell) return StartTown;
            if (candidateCache.TryGetValue(cell, out Town? cached)) return cached;

            Town? result = null;
            var random = new System.Random(CellSeed(cell, 2));
            float priority = (float)random.NextDouble();

            if (TryFindLand(CellCenter(cell, cellSize), cellSize, jitter, random,
                    out Vector2 pos, out float height))
            {
                Biome biome = terrain.GetBiome(pos.x, pos.y, height);
                bool nearRiver = terrain.BigRiverValue(pos.x, pos.y) < riverNear;
                float chance = BiomeChance(biome) * (nearRiver ? riverChanceBonus : 1f);

                TownSize size = TownSize.GasStation;
                if (random.NextDouble() < chance)
                {
                    float km = DistanceToBigTown(pos) / 1000f;
                    float medium = mediumChanceByDistance.Evaluate(km) * (nearRiver ? riverMediumBonus : 1f);
                    size = random.NextDouble() < medium ? TownSize.Medium : TownSize.Small;
                }
                result = new Town { position = pos, size = size, biome = biome, priority = priority, height = height };

            }

            candidateCache[cell] = result;
            return result;
        }
        
        public Town? GetTown(Vector2Int cell)
        {
            if (townCache.TryGetValue(cell, out Town? cached)) return cached;
            Town? result = ComputeTown(cell);
            townCache[cell] = result;
            return result;
        }

        Town? ComputeTown(Vector2Int cell)
        {
            if (cell == StartCell) return StartTown;
            Town? candidate = GetCandidate(cell);
            if (!candidate.HasValue) return null;
            Town town = candidate.Value;

            if (DistanceToBigTown(town.position) < minDistance) return null;

            for (int x = -1; x <= 1; x++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    if (x == 0 && z == 0) continue;
                    Town? other = GetCandidate(cell + new Vector2Int(x, z));
                    if (!other.HasValue) continue;
                    if (other.Value.priority <= town.priority) continue;
                    if (DistanceToBigTown(other.Value.position) < minDistance) continue;
                    if (Vector2.Distance(town.position, other.Value.position) < minDistance) return null;
                }
            }
            return town;
        }
        
        public TownLayout LayoutOf(TownSize size) => size switch
        {
            TownSize.GasStation => gasStationLayout,
            TownSize.Small => smallLayout,
            TownSize.Medium => mediumLayout,
            _ => largeLayout
        };

        public float MaxTownRadius => Mathf.Max(
            Mathf.Max(gasStationLayout.Radius, smallLayout.Radius),
            Mathf.Max(mediumLayout.Radius, largeLayout.Radius));

        readonly List<Town> heightBuffer = new();

        public float GetGroundHeight(float worldX, float worldZ)
        {
            float height = terrain.GetHeight(worldX, worldZ);
            var point = new Vector2(worldX, worldZ);
            GetTownsNear(point, MaxTownRadius, heightBuffer);

            foreach (Town t in heightBuffer)
            {
                TownLayout layout = LayoutOf(t.size);
                float d = Vector2.Distance(point, t.position);
                float edge = Mathf.InverseLerp(layout.flatRadius, layout.Radius, d);
                float k = 1f - Mathf.SmoothStep(0f, 1f, edge);
                height = Mathf.Lerp(height, t.height, k);
            }
            return height;
        }

        public void GetTownsNear(Vector2 center, float radius, List<Town> results)
        {
            results.Clear();
            AddTowns(center, radius, cellSize, false, results);
            AddTowns(center, radius, bigCellSize, true, results);
        }

        void AddTowns(Vector2 center, float radius, float size, bool big, List<Town> results)
        {
            Vector2Int min = WorldToCell(center - Vector2.one * radius, size);
            Vector2Int max = WorldToCell(center + Vector2.one * radius, size);

            for (int x = min.x; x <= max.x; x++)
            {
                for (int z = min.y; z <= max.y; z++)
                {
                    var cell = new Vector2Int(x, z);
                    Town? town = big ? GetBigTown(cell) : GetTown(cell);
                    if (town.HasValue && Vector2.Distance(center, town.Value.position) <= radius)
                        results.Add(town.Value);
                }
            }
        }
    }
}