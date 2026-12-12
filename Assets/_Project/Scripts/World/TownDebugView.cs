using System.Collections.Generic;
using UnityEngine;

namespace NatureGame
{
    public class TownDebugView : MonoBehaviour
    {
        [SerializeField] TownSettings towns;
        [SerializeField] Transform viewer;
        [Tooltip("Show towns within this distance (m)")]
        [SerializeField] float radius = 150000f;
        [Tooltip("Recalculate after moving this far (m)")]
        [SerializeField] float refreshDistance = 5000f;

        readonly List<Town> nearby = new();
        Vector2 lastCenter = new Vector2(float.MaxValue, float.MaxValue);

        void Start()
        {
            towns.ClearCache();
            Refresh();
        }

        void Update()
        {
            if (Vector2.Distance(ViewerPosition(), lastCenter) > refreshDistance) Refresh();
        }

        Vector2 ViewerPosition()
        {
            Vector3 p = viewer.position + FloatingOrigin.Offset;
            return new Vector2(p.x, p.z);
        }

        void Refresh()
        {
            lastCenter = ViewerPosition();
            towns.GetTownsNear(lastCenter, radius, nearby);
        }

        [ContextMenu("Log Nearby Towns")]
        void LogNearby()
        {
            Refresh();
            nearby.Sort((a, b) => Vector2.Distance(lastCenter, a.position)
                .CompareTo(Vector2.Distance(lastCenter, b.position)));

            foreach (Town t in nearby)
            {
                Vector2 dir = t.position - lastCenter;
                Debug.Log($"{t.size} ({t.biome})  {dir.magnitude / 1000f:F1} km  {Compass(dir)}");
            }
        }

        static string Compass(Vector2 dir)
        {
            float angle = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            return names[Mathf.RoundToInt(angle / 45f) % 8];
        }
        
        void OnGUI()
        {
            if (nearby.Count == 0) return;

            Vector2 here = ViewerPosition();
            Town nearest = nearby[0];
            float best = float.MaxValue;
            foreach (Town t in nearby)
            {
                float d = Vector2.Distance(here, t.position);
                if (d < best)
                {
                    best = d;
                    nearest = t;
                }
            }

            Vector2 dir = nearest.position - here;
            float heading = Mathf.Atan2(viewer.forward.x, viewer.forward.z) * Mathf.Rad2Deg;
            float target = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
            float turn = Mathf.DeltaAngle(heading, target);
            string side = turn > 0f ? "오른쪽" : "왼쪽";

            var style = new GUIStyle(GUI.skin.label) { fontSize = 24 };
            GUI.Label(new Rect(20, 20, 900, 40),
                $"가장 가까운 마을: {nearest.size}  {best / 1000f:F1} km  {Compass(dir)}  ({side} {Mathf.Abs(turn):F0}°)",
                style);
        }

        void OnDrawGizmos()
        {
            foreach (Town t in nearby)
            {
                Vector3 p = new Vector3(t.position.x, 0f, t.position.y) - FloatingOrigin.Offset;
                float r = RadiusOf(t.size);
                Gizmos.color = ColorOf(t.size);
                Gizmos.DrawWireSphere(p, r);
                Gizmos.DrawLine(p, p + Vector3.up * r * 3f);
            }
        }

        static float RadiusOf(TownSize size) => size switch
        {
            TownSize.GasStation => 500f,
            TownSize.Small => 1000f,
            TownSize.Medium => 2000f,
            _ => 4000f
        };

        static Color ColorOf(TownSize size) => size switch
        {
            TownSize.GasStation => Color.gray,
            TownSize.Small => Color.green,
            TownSize.Medium => Color.yellow,
            _ => Color.red
        };
    }
}