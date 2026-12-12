using UnityEngine;

namespace NatureGame
{
    public class ChunkData
    {
        public const int Version = 1;

        public int resolution;
        public float[] heights;
        public Color32[] colors;
    }
}