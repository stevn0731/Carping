using System.Collections.Generic;
using UnityEngine;

namespace NatureGame
{
    [DefaultExecutionOrder(-100)]
    public class ChunkManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] TerrainSettings settings;
        [SerializeField] Material terrainMaterial;
        [Tooltip("Chunks are loaded around this (usually the main camera)")]
        [SerializeField] Transform viewer;

        [Header("Chunks")]
        [Tooltip("Chunk width and length (m)")]
        [SerializeField] float chunkSize = 64f;
        [Tooltip("Number of cells per side")]
        [SerializeField] int resolution = 64;
        [Tooltip("How many chunks to load in each direction")]
        [SerializeField] int viewDistance = 4;
        [Tooltip("Max chunks to build per frame")]
        [SerializeField] int buildsPerFrame = 2;
        [Tooltip("Chunks to build immediately on start (so the car doesn't fall)")]
        [SerializeField] int initialBuildCount = 9;
        [SerializeField] TownSettings towns;
        [SerializeField] RoadSettings roads;
        
        [Header("Saving")]
        [Tooltip("Save generated chunks and load them next time. Turn off while tuning the terrain")]
        [SerializeField] bool saveChunks = true;
        
        readonly Dictionary<Vector2Int, TerrainChunk> chunks = new Dictionary<Vector2Int, TerrainChunk>();
        readonly List<Vector2Int> pending=new List<Vector2Int>();
        readonly HashSet<Vector2Int> pendingSet=new HashSet<Vector2Int>();

        private Vector2Int currentCenter;

        void Awake()
        {
            // Runs before every other script (see DefaultExecutionOrder), so nothing uses old cached towns or roads
            towns.ClearCache();
            roads.ClearCache();
        }

        void Start()
        {
            currentCenter = WorldToChunk(viewer.position + FloatingOrigin.Offset);
            RefreshChunks(currentCenter);
            BuildPending(initialBuildCount);
        }

        private void Update()
        {
            Vector2Int center = WorldToChunk(viewer.position + FloatingOrigin.Offset);
            if (center != currentCenter)
            {
                currentCenter = center;
                RefreshChunks(center);
            }
            
            BuildPending(buildsPerFrame);
        }

        Vector2Int WorldToChunk(Vector3 position)
        {
            int x=Mathf.FloorToInt(position.x/chunkSize);
            int z=Mathf.FloorToInt(position.z/chunkSize);
            return new Vector2Int(x,z);
        }

        void RefreshChunks(Vector2Int center)
        {
            for (int dz = -viewDistance; dz <= viewDistance; dz++)
            {
                for (int dx = -viewDistance; dx <= viewDistance; dx++)
                {
                    var coord = new Vector2Int(center.x + dx, center.y + dz);
                    if (chunks.ContainsKey(coord) || pendingSet.Contains(coord)) continue;
                    
                    pending.Add(coord);
                    pendingSet.Add(coord);
                }
            }

            pending.Sort((a, b) => (a - center).sqrMagnitude.CompareTo((b - center).sqrMagnitude));
            
            var toRemove = new List<Vector2Int>();
            foreach(var coord in chunks.Keys)
            {
                if(!IsInRange(coord,center)) toRemove.Add(coord);
            }

            foreach (var coord in toRemove)
            {
                Destroy(chunks[coord].gameObject);
                chunks.Remove(coord);
            }
        }

        bool IsInRange(Vector2Int coord, Vector2Int center)
        {
            return Mathf.Abs(coord.x-center.x)<=viewDistance && Mathf.Abs(coord.y-center.y)<=viewDistance;
        }

        void BuildPending(int maxCount)
        {
            int built = 0;
            while (built < maxCount && pending.Count > 0)
            {
                Vector2Int coord = pending[0];
                pending.RemoveAt(0);
                pendingSet.Remove(coord);

                if (!IsInRange(coord, currentCenter)) continue;
                if (chunks.ContainsKey(coord)) continue;

                CreateChunk(coord);
                built++;
            }
        }

        void CreateChunk(Vector2Int coord)
        {
            var go=new GameObject($"Chunk_{coord.x}_{coord.y}");
            go.transform.SetParent(transform);
            go.transform.position = new Vector3(coord.x * chunkSize, 0f, coord.y * chunkSize) - FloatingOrigin.Offset;
            
            var chunk = go.AddComponent<TerrainChunk>();
            go.GetComponent<MeshRenderer>().sharedMaterial = terrainMaterial;
            chunk.Build(settings, roads, chunkSize, resolution, coord, saveChunks);
            
            chunks.Add(coord,chunk);
        }
        
        [ContextMenu("Delete Saved World")]
        void DeleteSavedWorld()
        {
            ChunkStorage.DeleteWorld(settings.Seed);
            Debug.Log($"[ChunkManager] Deleted {ChunkStorage.WorldFolder(settings.Seed)}");
        }

        [ContextMenu("Open Save Folder")]
        void OpenSaveFolder()
        {
            string folder = ChunkStorage.WorldFolder(settings.Seed);
            System.IO.Directory.CreateDirectory(folder);
            Application.OpenURL("file://" + folder);
        }
        
    }
    
}