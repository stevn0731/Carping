using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NatureGame
{
    public class VehicleController : MonoBehaviour
    {
        [System.Serializable]
        public class Wheel
        {
            public WheelCollider collider;
            public Transform mesh;
            public bool steering;
            public bool handBrake;
        }
        [Header("Wheels")]
        [SerializeField] Wheel[] wheels;
        
        [Header("Engine")]
        [Tooltip("Engine torque distributed across all driven wheels (n*m)")]
        [SerializeField] float engineTorque = 1600f;
        [Tooltip("Top speed forward(km/h)")] 
        [SerializeField] float maxSpeedKmh = 150f;
        [Tooltip("Top speed in reverse(km/h)")]
        [SerializeField] float maxReverseSpeedKmh = 20f;
        
        [Tooltip("Engine torque ratio in reverse (0.5 = half)")]
        [SerializeField] float reverseTorqueRatio = 0.5f;
        
        [Header("Steering")]
        [Tooltip("Max steering angle")]
        [SerializeField] float maxSteeringAngle=40f;
        [Tooltip("Steering angle ratio at top speed")]
        [SerializeField] float highSpeedSteeringRatio = 0.3f;

        [Tooltip("Steering Speed")]
        [SerializeField]float steeringSpeed = 120f;
        
        [Header("Brake")]
        [Tooltip("Brake force per wheel(n*m)")]
        [SerializeField] float brakeForce = 3000f;
        [Tooltip("Brake force when not accelerating")]
        [SerializeField] float idleBrakeForce=80f;
        [Tooltip("StopSpeed")]
        [SerializeField] float stopSpeedKmh = 1f;
        [Tooltip("HandBrake")]
        [SerializeField] float handBrakeForce = 5000f;
        
        [Header("Body")]
        [Tooltip("CoM")]
        [SerializeField] Vector3 centerOfMass=new Vector3(0f, -0.5f, 0f);
        
        Rigidbody rb;
        float currentSteeringAngle;
        
        public bool InputEnabled{get; set; }
        
        public float SpeedKmh=>rb.linearVelocity.magnitude*3.6f;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.centerOfMass = centerOfMass;
        }

        public float ForwardSpeedKmh => Vector3.Dot(rb.linearVelocity, transform.forward)*3.6f;
        

        void FixedUpdate()
        {
            if (!InputEnabled)
            {
                ApplySteering(0f);
                ApplyHandBrake();
                return;
            }
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            float throttle = 0f;
            if (keyboard.wKey.isPressed) throttle += 1f;
            if (keyboard.sKey.isPressed) throttle -= 1f;

            float steeringInput = 0f;
            if (keyboard.dKey.isPressed) steeringInput += 1f;
            if (keyboard.aKey.isPressed) steeringInput -= 1f;

            bool handBrake = keyboard.spaceKey.isPressed;

            ApplySteering(steeringInput);
            
            if(handBrake) ApplyHandBrake();
            else ApplyDrive(throttle);
        }
        
        void ApplySteering(float steeringInput)
        {
            float speedRatio = Mathf.Clamp01(SpeedKmh / maxSpeedKmh);
            float angleLimit = maxSteeringAngle * Mathf.Lerp(1f, highSpeedSteeringRatio, speedRatio);
            float targetAngle = steeringInput * angleLimit;
            currentSteeringAngle = Mathf.MoveTowards(currentSteeringAngle, targetAngle, steeringSpeed * Time.fixedDeltaTime);

            foreach (var wheel in wheels)
            {
                if (wheel.steering)
                    wheel.collider.steerAngle = currentSteeringAngle;
            }
        }
        
        void ApplyDrive(float throttle)
        {
            float speed = ForwardSpeedKmh;
            float motor = 0f;
            float brake = 0f;

            if (throttle > 0f)
            {
                if (speed < -stopSpeedKmh) brake = brakeForce;
                else if (speed < maxSpeedKmh) motor = engineTorque;
            }
            else if (throttle < 0f)
            {
                if (speed > stopSpeedKmh) brake = brakeForce;
                else if (speed > -maxReverseSpeedKmh) motor = -engineTorque * reverseTorqueRatio;
            }
            else
            {
                brake = idleBrakeForce;
            }

            float motorPerWheel = motor / wheels.Length;

            foreach (var wheel in wheels)
            {
                wheel.collider.motorTorque = motorPerWheel;
                wheel.collider.brakeTorque = brake;
            }
        }

        void ApplyHandBrake()
        {
            foreach (var wheel in wheels)
            {
                wheel.collider.motorTorque = 0f;
                wheel.collider.brakeTorque = wheel.handBrake?handBrakeForce:0f;
            }
        }

        void LateUpdate()
        {
            foreach (var wheel in wheels)
            {
                if (wheel.mesh == null) continue;
                
                wheel.collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
                wheel.mesh.SetPositionAndRotation(pos, rot);
            }
        }
    }
}