using System.Collections.Generic;
using UnityEngine;

namespace NatureGame
{
    public class TownSpawner : MonoBehaviour
    {
        [SerializeField] TownSettings towns;
        [SerializeField] Transform viewer;
        [SerializeField] Material buildingMaterial;
        [SerializeField] Material landmarkMaterial;
        [Tooltip("Spawn towns closer than this (m)")]
        [SerializeField] float spawnDistance = 4000f;
        [Tooltip("Remove towns farther than this (m)")]
        [SerializeField] float despawnDistance = 5000f;
        [Tooltip("Check again after moving this far (m)")]
        [SerializeField] float refreshDistance = 200f;
        [Tooltip("Height of the pole at the town center (m)")]
        [SerializeField] float landmarkHeight = 60f;

        readonly Dictionary<Vector2, GameObject> spawned = new();
        readonly List<Town> nearby = new();
        readonly List<Vector2> toRemove = new();
        Vector2 lastCenter = new Vector2(float.MaxValue, float.MaxValue);

        void Update()
        {
            Vector2 center = ViewerPosition();
            if (Vector2.Distance(center, lastCenter) < refreshDistance) return;
            lastCenter = center;

            towns.GetTownsNear(center, spawnDistance, nearby);
            foreach (Town t in nearby)
            {
                if (!spawned.ContainsKey(t.position))
                    spawned.Add(t.position, SpawnTown(t));
            }

            toRemove.Clear();
            foreach (var pair in spawned)
            {
                if (Vector2.Distance(center, pair.Key) > despawnDistance)
                    toRemove.Add(pair.Key);
            }
            foreach (Vector2 key in toRemove)
            {
                Destroy(spawned[key]);
                spawned.Remove(key);
            }
        }

        Vector2 ViewerPosition()
        {
            Vector3 p = viewer.position + FloatingOrigin.Offset;
            return new Vector2(p.x, p.z);
        }

        GameObject SpawnTown(Town t)
        {
            var root = new GameObject($"Town_{t.size}_{t.biome}");
            root.transform.position = new Vector3(t.position.x, t.height, t.position.y) - FloatingOrigin.Offset;

            TownLayout layout = towns.LayoutOf(t.size);
            var random = new System.Random(TownSeed(t));

            AddBox(root.transform, Vector3.zero, new Vector3(2f, landmarkHeight, 2f), 0f, landmarkMaterial);

            for (int i = 0; i < layout.buildings; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = Mathf.Lerp(15f, layout.buildingSpread, (float)random.NextDouble());
                Vector3 position = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;

                Vector3 size = new Vector3(
                    Mathf.Lerp(6f, 18f, (float)random.NextDouble()),
                    Mathf.Lerp(3f, layout.maxBuildingHeight, (float)random.NextDouble()),
                    Mathf.Lerp(6f, 18f, (float)random.NextDouble()));
                float yaw = (float)random.NextDouble() * 360f;

                AddBox(root.transform, position, size, yaw, buildingMaterial);
            }
            return root;
        }

        static void AddBox(Transform parent, Vector3 localPosition, Vector3 size, float yaw, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPosition + Vector3.up * (size.y * 0.5f - 0.5f);
            box.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
        }

        static int TownSeed(Town t)
        {
            unchecked
            {
                int h = Mathf.RoundToInt(t.position.x) * 73856093;
                h ^= Mathf.RoundToInt(t.position.y) * 19349663;
                return h;
            }
        }
    }
}