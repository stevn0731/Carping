using UnityEngine;

namespace NatureGame
{
    // Puts the player and the car in the start town. If the start town moves, the spawn point moves with it.
    public class SpawnOnTerrain : MonoBehaviour
    {
        [SerializeField] TownSettings towns;
        [Tooltip("Optional. Without it, roads are ignored when finding the ground height")]
        [SerializeField] RoadSettings roads;
        [Tooltip("Objects to place at the spawn point. The first is placed exactly there, the rest beside it")]
        [SerializeField] Transform[] targets;
        [Tooltip("Height above the ground (m)")]
        [SerializeField] float heightOffset = 1f;
        [Tooltip("Spawn point, measured from the start town center (m). Keep it inside the flat area and clear of the center pole")]
        [SerializeField] Vector3 startOffset = new Vector3(0f, 0f, -10f);
        [Tooltip("Gap between targets, to the right of the first one (m)")]
        [SerializeField] float targetSpacing = 3f;

        void Awake()
        {
            if (towns == null)
            {
                Debug.LogError("[SpawnOnTerrain] Towns is empty");
                return;
            }

            Town start = towns.StartTown;
            Vector3 spawn = new Vector3(start.position.x, 0f, start.position.y) + startOffset;
            Vector3 firstMove = Vector3.zero;

            for (int i = 0; i < targets.Length; i++)
            {
                Vector3 position = spawn + Vector3.right * (i * targetSpacing);
                position.y = GroundHeight(position.x, position.z) + heightOffset;
                if (i == 0) firstMove = position - targets[i].position;
                MoveTo(targets[i], position);
            }

            // The chunk manager loads the ground around the main camera, so bring the camera along too.
            // Otherwise the first chunks are built at the old place and the car falls through.
            Camera main = Camera.main;
            if (main != null && System.Array.IndexOf(targets, main.transform) < 0)
                main.transform.position += firstMove;

            Physics.SyncTransforms();
            Debug.Log($"[SpawnOnTerrain] Start town at {start.position}, spawn at {spawn}");
        }

        static void MoveTo(Transform target, Vector3 position)
        {
            // A Rigidbody or CharacterController keeps its own position, so move those directly too.
            var controller = target.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;

            target.position = position;

            var body = target.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.position = position;
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            if (controller != null) controller.enabled = true;
        }

        float GroundHeight(float x, float z)
        {
            return roads != null ? roads.GetGroundHeight(x, z) : towns.GetGroundHeight(x, z);
        }
    }
}
