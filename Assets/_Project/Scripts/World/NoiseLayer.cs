using UnityEngine;

namespace NatureGame
{
    [System.Serializable]
    public class NoiseLayer
    {
        [Tooltip("Frequency of the first octave. Smaller = wider features")]
        public float scale = 0.01f;
        [Range(1, 8)] public int octaves = 4;
        [Range(0f, 1f)] public float persistence = 0.5f;
        public float lacunarity = 2f;
        [Tooltip("Pushes values away from 0.5 (Perlin values cluster in the middle)")]
        public float contrast = 1.5f;

        Vector2[] offsets;

        public bool IsBuilt => offsets != null && offsets.Length == octaves;

        public void Invalidate()
        {
            offsets = null;
        }

        public void Build(int seed, int salt, float offsetRange)
        {
            var random = new System.Random(seed * 31 + salt);
            offsets = new Vector2[octaves];

            for (int i = 0; i < octaves; i++)
            {
                float x = (float)(random.NextDouble() * 2 - 1) * offsetRange;
                float z = (float)(random.NextDouble() * 2 - 1) * offsetRange;
                offsets[i] = new Vector2(x, z);
            }
        }

        public float Sample(float worldX, float worldZ)
        {
            float amplitude = 1f;
            float frequency = scale;
            float total = 0f;
            float maxTotal = 0f;

            for (int i = 0; i < octaves; i++)
            {
                float sampleX = worldX * frequency + offsets[i].x;
                float sampleZ = worldZ * frequency + offsets[i].y;

                total += Mathf.PerlinNoise(sampleX, sampleZ) * amplitude;
                maxTotal += amplitude;

                amplitude *= persistence;
                frequency *= lacunarity;
            }

            float value = total / maxTotal;
            return Mathf.Clamp01((value - 0.5f) * contrast + 0.5f);
        }
    }
}