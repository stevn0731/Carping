using UnityEngine;

namespace NatureGame
{
    public struct Town
    {
        public Vector2 position;
        public TownSize size;
        public Biome biome;
        public float priority;
        public float height;
    }
}