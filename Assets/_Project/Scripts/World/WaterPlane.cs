using UnityEngine;

namespace NatureGame
{
    public class WaterPlane : MonoBehaviour
    {
        [SerializeField] TerrainSettings settings;
        [SerializeField] Transform viewer;

        void LateUpdate()
        {
            Vector3 position = viewer.position;
            position.y = settings.SeaLevel;
            transform.position = position;
        }
    }
}