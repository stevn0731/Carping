using System;
using System.IO;
using UnityEngine;

namespace NatureGame
{
    public static class ChunkStorage
    {
        public static string WorldFolder(int seed)
        {
            return Path.Combine(Application.persistentDataPath, "Worlds", $"World_{seed}");
        }

        static string ChunkPath(int seed, Vector2Int coord)
        {
            return Path.Combine(WorldFolder(seed), "Chunks", $"c_{coord.x}_{coord.y}.bin");
        }

        public static void Save(int seed, Vector2Int coord, ChunkData data)
        {
            string path = ChunkPath(seed, coord);
            Directory.CreateDirectory(Path.GetDirectoryName(path));

            using (var writer = new BinaryWriter(File.Create(path)))
            {
                writer.Write(ChunkData.Version);
                writer.Write(data.resolution);

                writer.Write(data.heights.Length);
                foreach (float h in data.heights)
                    writer.Write(h);

                writer.Write(data.colors.Length);
                foreach (Color32 c in data.colors)
                {
                    writer.Write(c.r);
                    writer.Write(c.g);
                    writer.Write(c.b);
                }
            }
        }

        public static bool TryLoad(int seed, Vector2Int coord, int resolution, out ChunkData data)
        {
            data = null;
            string path = ChunkPath(seed, coord);
            if (!File.Exists(path)) return false;

            try
            {
                using (var reader = new BinaryReader(File.OpenRead(path)))
                {
                    if (reader.ReadInt32() != ChunkData.Version) return false;
                    if (reader.ReadInt32() != resolution) return false;

                    var heights = new float[reader.ReadInt32()];
                    for (int i = 0; i < heights.Length; i++)
                        heights[i] = reader.ReadSingle();

                    var colors = new Color32[reader.ReadInt32()];
                    for (int i = 0; i < colors.Length; i++)
                        colors[i] = new Color32(reader.ReadByte(), reader.ReadByte(), reader.ReadByte(), 255);

                    data = new ChunkData { resolution = resolution, heights = heights, colors = colors };
                    return true;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[ChunkStorage] Failed to load {path}: {e.Message}");
                return false;
            }
        }

        public static void DeleteWorld(int seed)
        {
            string folder = WorldFolder(seed);
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }
}