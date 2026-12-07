using UnityEngine;
using UnityEngine.EventSystems;
#if FAKEWORLD_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FakeWorld.Input
{
    /// <summary>
    /// Cross-platform input reader built on the Unity Input System for Windows PC (Keyboard/Mouse/Gamepad)
    /// and Android (virtual joystick, touch camera drag, and touch action buttons).
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        public Vector2 MoveInput { get; private set; }
        public Vector2 LookInput { get; private set; }
        public float ZoomDelta { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsOrbitDragging { get; private set; }

        private bool _jumpQueued;
        private bool _interactQueued;
        private int _emoteQueued;
        private bool _mapToggleQueued;
        private bool _pauseToggleQueued;
        private bool _chatToggleQueued;
        private bool _adminToggleQueued;

        // Virtual Android / Touch HUD inputs
        private Vector2 _virtualMove;
        private Vector2 _virtualLookAccum;
        private bool _virtualSprint;

        private void Update()
        {
            Vector2 move = _virtualMove;
            Vector2 look = _virtualLookAccum;
            _virtualLookAccum = Vector2.zero;

            float zoom = 0f;
            bool sprint = _virtualSprint;
            bool orbitDrag = false;

#if FAKEWORLD_INPUT_SYSTEM
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                float x = 0f;
                float y = 0f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) x += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) y -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) y += 1f;

                if (x != 0f || y != 0f)
                {
                    move = new Vector2(x, y);
                }

                if (kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed)
                {
                    sprint = true;
                }

                if (kb.spaceKey.wasPressedThisFrame) _jumpQueued = true;
                if (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame) _interactQueued = true;
                if (kb.digit1Key.wasPressedThisFrame) _emoteQueued = 1;
                if (kb.digit2Key.wasPressedThisFrame) _emoteQueued = 2;
                if (kb.digit3Key.wasPressedThisFrame) _emoteQueued = 3;
                if (kb.mKey.wasPressedThisFrame) _mapToggleQueued = true;
                if (kb.escapeKey.wasPressedThisFrame) _pauseToggleQueued = true;
                if (kb.tKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) _chatToggleQueued = true;
                if (kb.f9Key.wasPressedThisFrame) _adminToggleQueued = true;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                bool pointerOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                bool rightHeld = mouse.rightButton.isPressed;
                bool leftDrag = mouse.leftButton.isPressed && !pointerOverUi;
                bool locked = Cursor.lockState == CursorLockMode.Locked;

                if (rightHeld || leftDrag || locked)
                {
                    Vector2 delta = mouse.delta.ReadValue();
                    look += delta * 0.16f;
                    orbitDrag = true;
                }

                if (!pointerOverUi)
                {
                    zoom += mouse.scroll.ReadValue().y * 0.008f;
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    move = stick;
                }

                Vector2 rStick = pad.rightStick.ReadValue();
                if (rStick.sqrMagnitude > 0.04f)
                {
                    look += rStick * (120f * Time.deltaTime);
                    orbitDrag = true;
                }

                if (pad.leftStickButton.isPressed || pad.rightShoulder.isPressed) sprint = true;
                if (pad.buttonSouth.wasPressedThisFrame) _jumpQueued = true;
                if (pad.buttonWest.wasPressedThisFrame) _interactQueued = true;
                if (pad.dpad.up.wasPressedThisFrame) _emoteQueued = 1;
                if (pad.dpad.right.wasPressedThisFrame) _emoteQueued = 2;
                if (pad.dpad.down.wasPressedThisFrame) _emoteQueued = 3;
                if (pad.selectButton.wasPressedThisFrame) _mapToggleQueued = true;
                if (pad.startButton.wasPressedThisFrame) _pauseToggleQueued = true;
            }
#else
            float lx = UnityEngine.Input.GetAxisRaw("Horizontal");
            float ly = UnityEngine.Input.GetAxisRaw("Vertical");
            if (lx != 0f || ly != 0f) move = new Vector2(lx, ly);
            if (UnityEngine.Input.GetKey(KeyCode.LeftShift)) sprint = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Space)) _jumpQueued = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.E) || UnityEngine.Input.GetKeyDown(KeyCode.F)) _interactQueued = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha1)) _emoteQueued = 1;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha2)) _emoteQueued = 2;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Alpha3)) _emoteQueued = 3;
            if (UnityEngine.Input.GetKeyDown(KeyCode.M)) _mapToggleQueued = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape)) _pauseToggleQueued = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.T)) _chatToggleQueued = true;
            if (UnityEngine.Input.GetKeyDown(KeyCode.F9)) _adminToggleQueued = true;
            if (UnityEngine.Input.GetMouseButton(1))
            {
                look += new Vector2(UnityEngine.Input.GetAxis("Mouse X"), UnityEngine.Input.GetAxis("Mouse Y")) * 2.5f;
                orbitDrag = true;
            }
            zoom += UnityEngine.Input.mouseScrollDelta.y * 0.4f;
#endif

            if (move.sqrMagnitude > 1f)
            {
                move.Normalize();
            }

            MoveInput = move;
            LookInput = look;
            ZoomDelta = zoom;
            IsSprinting = sprint;
            IsOrbitDragging = orbitDrag;
        }

        public bool ConsumeJumpPressed()
        {
            bool v = _jumpQueued;
            _jumpQueued = false;
            return v;
        }

        public bool ConsumeInteractPressed()
        {
            bool v = _interactQueued;
            _interactQueued = false;
            return v;
        }

        public int ConsumeEmoteSlot()
        {
            int v = _emoteQueued;
            _emoteQueued = 0;
            return v;
        }

        public bool ConsumeMapToggle()
        {
            bool v = _mapToggleQueued;
            _mapToggleQueued = false;
            return v;
        }

        public bool ConsumePauseToggle()
        {
            bool v = _pauseToggleQueued;
            _pauseToggleQueued = false;
            return v;
        }

        public bool ConsumeChatToggle()
        {
            bool v = _chatToggleQueued;
            _chatToggleQueued = false;
            return v;
        }

        public bool ConsumeAdminToggle()
        {
            bool v = _adminToggleQueued;
            _adminToggleQueued = false;
            return v;
        }

        // Virtual touch hooks for Android HUD
        public void SetVirtualMove(Vector2 axis) => _virtualMove = Vector2.ClampMagnitude(axis, 1f);
        public void AddVirtualLook(Vector2 delta) => _virtualLookAccum += delta;
        public void SetVirtualSprint(bool active) => _virtualSprint = active;
        public void TriggerVirtualJump() => _jumpQueued = true;
        public void TriggerVirtualInteract() => _interactQueued = true;
        public void TriggerVirtualEmote(int slot) => _emoteQueued = slot;
    }
}
