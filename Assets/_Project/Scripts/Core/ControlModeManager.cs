using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NatureGame
{
    public class ControlModeManager : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] PlayerController player;
        [SerializeField] VehicleController vehicle;
        [Tooltip("Where the player stands after exiting")]
        [SerializeField] Transform driverDoorPoint;

        [Header("Cameras")]
        [SerializeField] CinemachineCamera vehicleCamera;
        [Tooltip("Mouse orbit input of the vehicle camera")]
        [SerializeField] CinemachineInputAxisController vehicleCameraInput;
        [SerializeField] CinemachineCamera firstPersonCamera;
        [SerializeField] int activePriority = 20;
        [SerializeField] int inactivePriority = 10;

        [Header("Rules")]
        [SerializeField] ControlMode startMode = ControlMode.Driving;
        [Tooltip("Max distance from the door to get in (m)")]
        [SerializeField] float enterDistance = 2.5f;

        public ControlMode Mode { get; private set; }

        void Start()
        {
            SetMode(startMode);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if(keyboard == null) return;

            if (keyboard.eKey.wasPressedThisFrame)
            {
                if (Mode == ControlMode.Driving) TryExit();
                else TryEnter();
            }
        }
        
        void TryExit()
        {
            player.gameObject.SetActive(true);
            player.Teleport(driverDoorPoint.position, driverDoorPoint.eulerAngles.y);
            SetMode(ControlMode.OnFoot);
        }

        void TryEnter()
        {
            float distance = Vector3.Distance(player.transform.position, driverDoorPoint.position);
            if (distance > enterDistance) return;
            
            SetMode(ControlMode.Driving);
        }

        void SetMode(ControlMode mode)
        {
            Mode = mode;
            bool driving = mode == ControlMode.Driving;
            
            vehicle.InputEnabled=driving;
            player.gameObject.SetActive(!driving);
            
            vehicleCamera.Priority=driving ? activePriority : inactivePriority;
            firstPersonCamera.Priority=driving ? inactivePriority : activePriority;
            
            if(vehicleCameraInput!=null)
                vehicleCameraInput.enabled=driving;
        }
    }
}