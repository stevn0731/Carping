using UnityEngine;

namespace NatureGame
{
    public class SpawnOnTerrain : MonoBehaviour
    {
        [SerializeField] TownSettings towns;
        [Tooltip("Objects to place on the ground at start")]
        [SerializeField] Transform[] targets;
        [Tooltip("Height above the ground (m)")]
        [SerializeField] float heightOffset = 1f;
        [Tooltip("Where to start, measured from the start town center (m). Keeps clear of the center pole")]
        [SerializeField] Vector3 startOffset = new Vector3(0f, 0f, -10f);

        void Awake()
        {
            Town start = towns.StartTown;
            Vector3 center = new Vector3(start.position.x, 0f, start.position.y) + startOffset;

            foreach (var target in targets)
            {
                Vector3 position = center + new Vector3(target.position.x, 0f, target.position.z);
                position.y = towns.GetGroundHeight(position.x, position.z) + heightOffset;
                target.position = position;
            }
        }
    }
}