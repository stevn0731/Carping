using UnityEngine;

namespace NatureGame
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider))]
    public class TerrainChunk : MonoBehaviour
    {
        [Header("Size")]
        [Tooltip("Chunk width and length (m)")]
        [SerializeField] float size = 64f;
        [Tooltip("Number of cells per side")]
        [SerializeField] int resolution = 64;

        [Header("Terrain")]
        [SerializeField] TerrainSettings settings;
        [SerializeField] RoadSettings roads;

        Mesh mesh;

        public void Build(TerrainSettings settings, RoadSettings roads, float size, int resolution, Vector2Int coord, bool useSaves)
        {
            this.settings = settings;
            this.roads = roads;
            this.size = size;
            this.resolution = resolution;

            ChunkData data;
            if (useSaves && ChunkStorage.TryLoad(settings.Seed, coord, resolution, out data))
            {
                // 저장된 청크를 불러왔음
            }
            else
            {
                data = CreateData();
                if (useSaves) ChunkStorage.Save(settings.Seed, coord, data);
            }

            BuildMesh(data);
        }

        [ContextMenu("Generate")]
        public void Generate()
        {
            BuildMesh(CreateData());
        }

        ChunkData CreateData()
        {
            Vector3 origin = transform.position + FloatingOrigin.Offset;
            int vertsPerSide = resolution + 1;
            int borderedSide = vertsPerSide + 2;
            float cellSize = size / resolution;

            // 1. 높이 (테두리 포함)
            var heights = new float[borderedSide * borderedSide];
            for (int z = 0; z < borderedSide; z++)
            {
                for (int x = 0; x < borderedSide; x++)
                {
                    float worldX = origin.x + (x - 1) * cellSize;
                    float worldZ = origin.z + (z - 1) * cellSize;
                    heights[z * borderedSide + x] = roads != null
                        ? roads.GetGroundHeight(worldX, worldZ)
                        : settings.GetHeight(worldX, worldZ);
                }
            }

            // 2. 색
            var colors = new Color32[vertsPerSide * vertsPerSide];
            for (int z = 0; z < vertsPerSide; z++)
            {
                for (int x = 0; x < vertsPerSide; x++)
                {
                    float height = heights[(z + 1) * borderedSide + (x + 1)];
                    Vector3 normal = NormalAt(heights, borderedSide, x + 1, z + 1, cellSize);
                    float worldX = origin.x + x * cellSize;
                    float worldZ = origin.z + z * cellSize;
                    Color color = settings.GetGroundColor(worldX, worldZ, height, normal);
                    if (roads != null)
                        color = Color.Lerp(color, roads.RoadColor, roads.GetRoadAmount(worldX, worldZ));
                    colors[z * vertsPerSide + x] = color;
                }
            }

            return new ChunkData { resolution = resolution, heights = heights, colors = colors };
        }

        void BuildMesh(ChunkData data)
        {
            int vertsPerSide = resolution + 1;
            int borderedSide = vertsPerSide + 2;
            float cellSize = size / resolution;

            // 1. 꼭짓점과 법선
            var vertices = new Vector3[vertsPerSide * vertsPerSide];
            var normals = new Vector3[vertices.Length];
            for (int z = 0; z < vertsPerSide; z++)
            {
                for (int x = 0; x < vertsPerSide; x++)
                {
                    int i = z * vertsPerSide + x;
                    float height = data.heights[(z + 1) * borderedSide + (x + 1)];
                    vertices[i] = new Vector3(x * cellSize, height, z * cellSize);
                    normals[i] = NormalAt(data.heights, borderedSide, x + 1, z + 1, cellSize);
                }
            }

            // 2. 삼각형
            var triangles = new int[resolution * resolution * 6];
            int t = 0;
            for (int z = 0; z < resolution; z++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    int i = z * vertsPerSide + x;

                    triangles[t++] = i;
                    triangles[t++] = i + vertsPerSide;
                    triangles[t++] = i + 1;

                    triangles[t++] = i + 1;
                    triangles[t++] = i + vertsPerSide;
                    triangles[t++] = i + vertsPerSide + 1;
                }
            }

            // 3. 메시
            if (mesh == null)
            {
                mesh = new Mesh();
                mesh.name = "Terrain Mesh";
            }
            else
            {
                mesh.Clear();
            }

            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.normals = normals;
            mesh.colors32 = data.colors;
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            GetComponent<MeshCollider>().sharedMesh = mesh;
        }

        static Vector3 NormalAt(float[] heights, int borderedSide, int bx, int bz, float cellSize)
        {
            float left  = heights[bz * borderedSide + (bx - 1)];
            float right = heights[bz * borderedSide + (bx + 1)];
            float down  = heights[(bz - 1) * borderedSide + bx];
            float up    = heights[(bz + 1) * borderedSide + bx];
            return new Vector3(left - right, 2f * cellSize, down - up).normalized;
        }

        void OnDestroy()
        {
            if (mesh != null)
                Destroy(mesh);
        }
    }
}