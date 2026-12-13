using System;
using UnityEngine;

namespace NatureGame
{
    public class GameClock : MonoBehaviour
    {
        [Header("Time")]

        [Tooltip("Time ratio")] 
        [SerializeField] float timeScale = 30f;
        [Tooltip("Time when Game started")]
        [Range(0f, 24f)] [SerializeField] float startHour = 8f;
        
        [Header("Day and Night")]
        [Range(0f, 24f)] [SerializeField] float sunrise = 6f;
        [Range(0f, 24f)] [SerializeField] float sunset=21f;
        
        [Header("Sun")]
        [SerializeField] Light sun;
        [Tooltip("Highest Sun Angle")]
        [SerializeField] float maxSunElevation=60f;
        [SerializeField] float sunIntensity=1.2f;
        [Tooltip("Ambient light strength at night")]
        [SerializeField] float nightAmbient=0.15f;
        [Tooltip("Ambient light strength at day")]
        [SerializeField] float dayAmbient=1f;

        [Header("Moon")] 
        [SerializeField] Light moon;
        [SerializeField]  float moonIntensity=0.15f;
        
        [Header("Debug")]
        [SerializeField] bool showDebug=true;

        public event Action<float> Advanced;
        public event Action<int> NewDay;
        
        public double TotalHours { get; private set; }
        public int Day=> (int)(TotalHours/24)+1;
        public float HourOfDay => (float)(TotalHours%24);
        public bool IsNight => HourOfDay < sunrise || HourOfDay >= sunset;
        public bool Paused { get; set; }
        public string TimeText => $"Day{Day} {(int)HourOfDay:00}:{(int)(HourOfDay % 1f * 60f):00}";

        void Awake()
        {
            TotalHours = startHour;
            UpdateSun();
        }

        private void Update()
        {
            if (Paused) return;
            float hours = Time.deltaTime * timeScale / 3600f;
            Advance(hours);
        }

        public void Advance(float hours)
        {
            if (hours <= 0f) return;

            int dayBefore = Day;
            TotalHours += hours;

            Advanced?.Invoke(hours);
            if (Day != dayBefore) NewDay?.Invoke(Day);

            UpdateSun();
        }

        public void Skip(float hours, float step = 1f)
        {
            while (hours > 0f)
            {
                float h = Mathf.Min(step, hours);
                Advance(h);
                hours -= h;
            }
        }

        void UpdateSun()
        {
            if (sun == null) return;

            float hour = HourOfDay;
            float elevation;
            float azimuth;

            if (!IsNight)
            {
                float t = Mathf.InverseLerp(sunrise, sunset, hour);
                elevation = Mathf.Sin(t * Mathf.PI) * maxSunElevation;
                azimuth = Mathf.Lerp(270f, 450f, t);
            }
            else
            {
                float nightLength = 24f - (sunset - sunrise);
                float sinceSunset = (hour - sunset + 24f) % 24f;
                float t = sinceSunset / nightLength;
                elevation = -Mathf.Sin(t * Mathf.PI) * maxSunElevation;
                azimuth = Mathf.Lerp(90f, 270f, t);
            }
            

            sun.transform.rotation = Quaternion.Euler(elevation, azimuth, 0f);

            float light = Mathf.Clamp01(Mathf.Sin(elevation * Mathf.Deg2Rad) * 4f);
            sun.intensity=sunIntensity * light;
            RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbient, dayAmbient, light);
            if (moon != null)
            {
                moon.transform.rotation=Quaternion.Euler(-elevation, azimuth+180f, 0f);
                float moonlight = Mathf.Clamp01(Mathf.Sin(-elevation * Mathf.Deg2Rad) * 4f);
                moon.intensity=moonIntensity * moonlight;
            }
        }
        

        [ContextMenu("Skip 1 hour")]
        void SkipOneHour() => Skip(1f);
        [ContextMenu("Skip 8 hours")]
        void SkipEightHours() => Skip(8f);

        void OnGUI()
        {
            if (!showDebug) return;
            var style=new GUIStyle(GUI.skin.label) {fontSize=24,alignment=TextAnchor.UpperRight};
            GUI.Label(new Rect(Screen.width-420,20,400,40),TimeText,style);
        }
    }
}