using System;
using UnityEngine;

namespace NatureGame
{
    [Serializable]
    public class RiverLayer
    {
        public NoiseLayer noise = new NoiseLayer();
        [Tooltip("River half-width in noise units")]
        public float width = 0.006f;
        [Tooltip("Bank width in noise units")]
        public float bankWidth = 0.015f;
        [Tooltip("River bed depth below sea level (m)")]
        public float depth = 3f;

        public float Closeness(float worldX, float worldZ, float widthScale)
        {
            float r = Mathf.Abs(noise.Sample(worldX, worldZ) * 2f - 1f);
            float w = width * widthScale;
            float bank = bankWidth * widthScale;
            float t = Mathf.InverseLerp(w, w + bank, r);
            return 1f - Mathf.SmoothStep(0f, 1f, t);
        }
    }
}