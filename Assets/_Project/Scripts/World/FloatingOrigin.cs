using System;
using Unity.Cinemachine;
using UnityEngine;

namespace NatureGame
{
    public class FloatingOrigin : MonoBehaviour
    {
        [Tooltip("Usually the main camera")]
        [SerializeField] Transform focus;
        [Tooltip("Shift the world when the focus is this far from the origin (m)")]
        [SerializeField] float threshold = 1000f;
        [Tooltip("Shift in steps of this size. Use the chunk size")]
        [SerializeField] float step = 64f;
        [Tooltip("Targets that Cinemachine cameras follow")]
        [SerializeField] Transform[] cameraTargets;

        public static Vector3 Offset { get; private set; }
        public static event Action<Vector3> Shifted;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Offset = Vector3.zero;
            Shifted = null;
        }

        void LateUpdate()
        {
            Vector3 p = focus.position;
            if (Mathf.Abs(p.x) < threshold && Mathf.Abs(p.z) < threshold) return;

            var shift = new Vector3(
                Mathf.Round(p.x / step) * step,
                0f,
                Mathf.Round(p.z / step) * step);

            ShiftWorld(shift);
        }

        void ShiftWorld(Vector3 shift)
        {
            foreach (var root in gameObject.scene.GetRootGameObjects())
            {
                root.transform.position -= shift;
            }

            Physics.SyncTransforms();

            foreach (var target in cameraTargets)
            {
                CinemachineCore.OnTargetObjectWarped(target, -shift);
            }

            Offset += shift;
            Shifted?.Invoke(shift);

            Debug.Log($"[FloatingOrigin] Shifted by {shift}. Total offset: {Offset}");
        }
    }
}