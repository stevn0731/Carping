using System;
using UnityEngine;

namespace NatureGame
{
    [CreateAssetMenu(menuName = "Game/Terrain Settings", fileName = "TerrainSettings")]
    public class TerrainSettings : ScriptableObject
    {
        [Header("Seed")]
        [Tooltip("Same seed = same world")]
        [SerializeField] int seed = 12345;
        [Tooltip("Range of random offsets made from the seed")]
        [SerializeField] float offsetRange = 10000f;

        [Header("Continentalness: ocean → coast → inland")]
        [SerializeField] NoiseLayer continentalness = new NoiseLayer { scale = 0.0008f, octaves = 4, contrast = 2f };
        [Tooltip("Continentalness (0~1) → base height (m)")]
        [SerializeField] AnimationCurve continentalnessToHeight = new AnimationCurve(
            new Keyframe(0f, -25f),
            new Keyframe(0.35f, -3f),
            new Keyframe(0.45f, 2f),
            new Keyframe(1f, 15f));

        [Header("Erosion: mountains → flat plains")]
        [SerializeField] NoiseLayer erosion = new NoiseLayer { scale = 0.0015f, octaves = 3, contrast = 2f };
        [Tooltip("Erosion (0~1) → how tall mountains can be (m)")]
        [SerializeField] AnimationCurve erosionToAmplitude = new AnimationCurve(
            new Keyframe(0f, 60f),
            new Keyframe(0.4f, 15f),
            new Keyframe(1f, 2f));

        [Header("Peaks & Valleys")]
        [SerializeField] NoiseLayer weirdness = new NoiseLayer { scale = 0.003f, octaves = 4, contrast = 1.5f };
        [Tooltip("Peaks & valleys (-1~1) → shape (-1 valley, +1 peak)")]
        [SerializeField] AnimationCurve peaksToShape = new AnimationCurve(
            new Keyframe(-1f, -0.6f),
            new Keyframe(0f, 0.1f),
            new Keyframe(1f, 1f));

        [Header("Detail")]
        [SerializeField] NoiseLayer detail = new NoiseLayer { scale = 0.03f, octaves = 3, contrast = 1f };
        [Tooltip("Height of small bumps (m)")] 
        [SerializeField] float detailHeight = 2f;
        
        [Header("Climate")]
        [SerializeField] NoiseLayer temperature = new NoiseLayer { scale = 0.0012f, octaves = 3, contrast = 2f };
        [SerializeField] NoiseLayer humidity = new NoiseLayer { scale = 0.0012f, octaves = 3, contrast = 2f };

        [Header("Biome Rules")]
        [Tooltip("Height of the sea surface (m)")]
        [SerializeField] float seaLevel = 0f;
        [Tooltip("Beach: up to this height above sea level (m)")]
        [SerializeField] float beachHeight = 3f;
        [Tooltip("Beach: only where continentalness is below this")]
        [SerializeField] float beachContinentalness = 0.5f;
        [Tooltip("Desert: temperature above this")]
        [SerializeField] float desertTemperature = 0.6f;
        [Tooltip("Desert: humidity below this")]
        [SerializeField] float desertHumidity = 0.4f;
        [Tooltip("Humidity added near the sea, so deserts only form far inland")]
        [SerializeField] float coastHumidity = 0.35f;
        [Tooltip("How far inland the sea adds humidity (continentalness units above Beach Continentalness)")]
        [SerializeField] float coastHumidityRange = 0.2f;
        [Tooltip("Rivers and streams dry up this far before a desert starts (temperature/humidity units)")]
        [SerializeField] float desertRiverMargin = 0.08f;
        [Tooltip("Forest: humidity above this")]
        [SerializeField] float forestHumidity = 0.55f;
        [Tooltip("Slopes steeper than this become rock (normal.y)")]
        [SerializeField] float rockSlope = 0.75f;

        [Header("Ground Colors")]
        [SerializeField] Color oceanFloorColor = new Color(0.55f, 0.50f, 0.40f);
        [SerializeField] Color beachColor = new Color(0.93f, 0.87f, 0.66f);
        [SerializeField] Color desertColor = new Color(0.86f, 0.70f, 0.45f);
        [SerializeField] Color grasslandColor = new Color(0.47f, 0.63f, 0.28f);
        [SerializeField] Color forestColor = new Color(0.22f, 0.40f, 0.18f);
        [SerializeField] Color rockColor = new Color(0.45f, 0.43f, 0.40f);
        
        [Header("Big Rivers")]
        [SerializeField] RiverLayer bigRiver = new RiverLayer
        {
            noise = new NoiseLayer { scale = 0.000035f, octaves = 3, contrast = 1f },
            width = 0.0007f, bankWidth = 0.0014f, depth = 3f
        };

        [Header("Streams")]
        [SerializeField] RiverLayer stream = new RiverLayer
        {
            noise = new NoiseLayer { scale = 0.0005f, octaves = 3, contrast = 1f },
            width = 0.0015f, bankWidth = 0.004f, depth = 0.6f
        };

        [Header("Fords: shallow spots on big rivers")]
        [SerializeField] NoiseLayer ford = new NoiseLayer { scale = 0.002f, octaves = 2, contrast = 1f };
        [Tooltip("Ford where the ford noise is above this (higher = fewer fords)")]
        [SerializeField] float fordThreshold = 0.65f;
        [Tooltip("How softly a ford starts and ends (noise units)")]
        [SerializeField] float fordBlend = 0.05f;
        [Tooltip("Water depth at a ford (m). The Wrangler can cross about 0.76m")]
        [SerializeField] float fordDepth = 0.5f;
        [Tooltip("Fords are this many times wider, with gentler banks")]
        [SerializeField] float fordWidthScale = 2f;

        [Header("River Fade")]
        [Tooltip("Rivers start to fade above this height (m)")]
        [SerializeField] float riverFadeStart = 20f;
        [Tooltip("Rivers disappear above this height (m)")]
        [SerializeField] float riverFadeEnd = 35f;

        [Header("Color Blending")]
        [Tooltip("How wide biome borders blend (noise units)")]
        [SerializeField] float climateBlend = 0.05f;
        [Tooltip("How wide the rock border blends (normal.y)")]
        [SerializeField] float slopeBlend = 0.05f;

        public float SeaLevel => seaLevel;
        public int Seed => seed;

        private void OnValidate()
        {
            continentalness.Invalidate();
            erosion.Invalidate();
            weirdness.Invalidate();
            detail.Invalidate();
            temperature.Invalidate();
            humidity.Invalidate();
            bigRiver.noise.Invalidate();
            stream.noise.Invalidate();
            ford.Invalidate();
        }

        void EnsureBuilt()
        {
            if (!continentalness.IsBuilt) continentalness.Build(seed, 1, offsetRange);
            if (!erosion.IsBuilt) erosion.Build(seed, 2, offsetRange);
            if(!weirdness.IsBuilt) weirdness.Build(seed, 3, offsetRange);
            if (!detail.IsBuilt) detail.Build(seed, 4, offsetRange);
            if (!temperature.IsBuilt) temperature.Build(seed, 5, offsetRange);
            if (!humidity.IsBuilt) humidity.Build(seed, 6, offsetRange);
            if (!bigRiver.noise.IsBuilt) bigRiver.noise.Build(seed, 7, offsetRange);
            if (!stream.noise.IsBuilt) stream.noise.Build(seed, 8, offsetRange);
            if (!ford.IsBuilt) ford.Build(seed, 9, offsetRange);
        }

        public float GetHeight(float worldX, float worldZ)
        {
            EnsureBuilt();
            
            float c = continentalness.Sample(worldX, worldZ);
            float e = erosion.Sample(worldX, worldZ);
            
            float w =weirdness.Sample(worldX, worldZ)*2f-1f;
            float pv = 1f - Mathf.Abs(3f * Mathf.Abs(w) - 2f);
            
            float baseHeight=continentalnessToHeight.Evaluate(c);
            float mountainSize=erosionToAmplitude.Evaluate(e);
            float shape = peaksToShape.Evaluate(pv);
            float bumps=(detail.Sample(worldX, worldZ)-0.5f)*2f*detailHeight;
            
            float height=baseHeight+mountainSize*shape+bumps;
            return CarveRivers(height, worldX, worldZ);
        }
        
        public float BigRiverValue(float worldX, float worldZ)
        {
            EnsureBuilt();
            if (Dryness(worldX, worldZ, desertRiverMargin) > 0.5f) return 1f;   // dried up in the desert
            return Mathf.Abs(bigRiver.noise.Sample(worldX, worldZ) * 2f - 1f);
        }

        float RiverCloseness(float worldX, float worldZ)
        {
            float wet = 1f - Dryness(worldX, worldZ, desertRiverMargin);
            return Mathf.Max(bigRiver.Closeness(worldX, worldZ, 1f),
                stream.Closeness(worldX, worldZ, 1f)) * wet;
        }

        // Humidity, plus extra near the sea. Deserts can't form on the coast.
        float Humidity(float worldX, float worldZ)
        {
            float h = humidity.Sample(worldX, worldZ);
            float c = continentalness.Sample(worldX, worldZ);
            float coast = 1f - Mathf.InverseLerp(beachContinentalness, beachContinentalness + coastHumidityRange, c);
            return Mathf.Clamp01(h + coastHumidity * coast);
        }

        // 0 = not desert, 1 = desert. A positive margin makes the "desert" area a little bigger.
        float Dryness(float worldX, float worldZ, float margin)
        {
            float t = temperature.Sample(worldX, worldZ);
            float h = Humidity(worldX, worldZ);
            return Blend(t, desertTemperature - margin, climateBlend)
                   * (1f - Blend(h, desertHumidity + margin, climateBlend));
        }

        float CarveRivers(float height, float worldX, float worldZ)
        {
            float fade = 1f - Mathf.InverseLerp(riverFadeStart, riverFadeEnd, height);
            fade *= 1f - Dryness(worldX, worldZ, desertRiverMargin);   // no rivers in or near deserts

            float f = Blend(ford.Sample(worldX, worldZ), fordThreshold, fordBlend);
            float bigDepth = Mathf.Lerp(bigRiver.depth, fordDepth, f);
            float widthScale = Mathf.Lerp(1f, fordWidthScale, f);
            float big = bigRiver.Closeness(worldX, worldZ, widthScale) * fade;
            height = CarveTo(height, seaLevel - bigDepth, big);

            float small = stream.Closeness(worldX, worldZ, 1f) * fade;
            height = CarveTo(height, seaLevel - stream.depth, small);

            return height;
        }

        float CarveTo(float height, float bed, float strength)
        {
            if (height <= bed) return height;
            return Mathf.Lerp(height, bed, strength);
        }
        
        public Biome GetBiome(float worldX, float worldZ, float height)
        {
            EnsureBuilt();

            if (height < seaLevel) return Biome.Ocean;

            float c = continentalness.Sample(worldX, worldZ);
            bool nearWater = c < beachContinentalness || RiverCloseness(worldX, worldZ) > 0.5f;
            if(nearWater&&height<seaLevel+beachHeight) return Biome.Beach;
            
            float t = temperature.Sample(worldX, worldZ);
            float h = Humidity(worldX, worldZ);

            if (t > desertTemperature && h < desertHumidity) return Biome.Desert;
            if (h > forestHumidity) return Biome.Forest;
            return Biome.Grassland;
        }
        
        public Color GetGroundColor(float worldX, float worldZ, float height, Vector3 normal)
        {
            EnsureBuilt();
            if (height < seaLevel) return oceanFloorColor;

            float h = Humidity(worldX, worldZ);

            float forest = Blend(h, forestHumidity, climateBlend);
            float desert = Dryness(worldX, worldZ, 0f);

            Color color = Color.Lerp(grasslandColor, forestColor, forest);
            color = Color.Lerp(color, desertColor, desert);

            float c = continentalness.Sample(worldX, worldZ);
            float coast = 1f - Blend(c, beachContinentalness, climateBlend);
            float lowland = 1f - Mathf.InverseLerp(seaLevel + beachHeight - 1f, seaLevel + beachHeight + 1f, height);
            float beach = Mathf.Max(coast, RiverCloseness(worldX,worldZ)) * lowland;
            color = Color.Lerp(color, beachColor, beach);

            float rock = 1f - Blend(normal.y, rockSlope, slopeBlend);
            color = Color.Lerp(color, rockColor, rock);

            return color;
        }

        float Blend(float value, float threshold, float width)
        {
            float t = Mathf.InverseLerp(threshold - width, threshold + width, value);
            return Mathf.SmoothStep(0f, 1f, t);
        }
    }
}