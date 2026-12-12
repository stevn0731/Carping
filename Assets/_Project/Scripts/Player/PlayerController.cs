using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace NatureGame
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        
        [Header("References")] 
        [Tooltip("Position of Eyes")] 
        [SerializeField] private Transform head;
        
        [Header("Move")]
        [Tooltip("How fast the player moves(m/s)")]
        [SerializeField] float walkSpeed=3.5f;
        [Tooltip("How fast the player runs(m/s)")]
        [SerializeField] float runSpeed=6.5f;
        
        [Header("Look")]
        [Tooltip("Mouse Sensitivity(angle/pixel)")]
        [SerializeField] float mouseSensitivity=0.1f;
        [Tooltip("Max angle for up and down(angle)")]
        [SerializeField] float pitchLimit=85f;
        
        [Header("Jump&Gravity")]
        [Tooltip("Gravitational Acceleration(g)")]
        [SerializeField] float gravity=-20f;
        [Tooltip("Jump Height(m)")]
        [SerializeField] float jumpHeight=1f;

        [Tooltip("Grounded gravity(m/s)")] 
        [SerializeField] float groundedVelocity = -2f;
        
        CharacterController controller;
        float pitch;
        float verticalVelocity;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
        }

        void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null) return;

            Look(mouse);
            Move(keyboard);
            
        }

        void Look(Mouse mouse)
        {
            Vector2 delta = mouse.delta.ReadValue()*mouseSensitivity;
            
            transform.Rotate(0f, delta.x, 0f);
            
            pitch -= delta.y;
            pitch = Mathf.Clamp(pitch, -pitchLimit, pitchLimit);
            head.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Move(Keyboard keyboard)
        {
            Vector2 input=Vector2.zero;
            if (keyboard.wKey.isPressed) input.y += 1f;
            if (keyboard.sKey.isPressed) input.y -= 1f;
            if (keyboard.dKey.isPressed) input.x += 1f;
            if (keyboard.aKey.isPressed) input.x -= 1f;
            input=Vector2.ClampMagnitude(input,1f);
            
            float speed=keyboard.leftShiftKey.isPressed ? runSpeed : walkSpeed;
            Vector3 move = (transform.right * input.x + transform.forward * input.y)*speed;
            
            if(controller.isGrounded)
            {
                if(verticalVelocity<0f)
                    verticalVelocity=groundedVelocity;
                
                if(keyboard.spaceKey.wasPressedThisFrame)
                    verticalVelocity=Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            
            verticalVelocity+=gravity*Time.deltaTime;
            move.y=verticalVelocity;
            
            controller.Move(move*Time.deltaTime);
        }

        public void Teleport(Vector3 position, float yaw)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position,Quaternion.Euler(0f,yaw,0f));
            controller.enabled = true;
            
            pitch = 0f;
            head.localRotation = Quaternion.identity;
            verticalVelocity = 0f;
        }
    }
    
}
