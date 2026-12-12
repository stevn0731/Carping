using System;
using UnityEngine; 
using UnityEngine.InputSystem;

namespace NatureGame
{
    public class CursorController : MonoBehaviour
    {
        private void Start()
        {
            SetLocked(true);
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                bool isLocked = Cursor.lockState==CursorLockMode.Locked;
                SetLocked(!isLocked);
            }
        }

        void SetLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}