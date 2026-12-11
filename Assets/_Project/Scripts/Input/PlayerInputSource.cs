using LacViet.Input.Touch;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LacViet.Input
{
    /// <summary>
    /// Human input: keyboard + mouse, gamepad and on-screen touch controls merged into one IInputSource.
    /// Runs before gameplay scripts so values are ready for this frame.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInputSource : MonoBehaviour, IInputSource
    {
        [SerializeField] private InputConfig config;
        [SerializeField] private TouchControls touchControls;

        private InputAction _move;
        private InputAction _lookMouse;
        private InputAction _lookStick;
        private InputAction _jump;
        private InputAction _dodge;
        private InputAction _sprint;
        private InputAction _unlockCursor;

        private bool _touchSprintToggled;

        public Vector2 Move { get; private set; }
        public Vector2 Look { get; private set; }
        public bool SprintHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool DodgePressed { get; private set; }

        public InputConfig Config => config;
        public bool TouchMode => touchControls != null && touchControls.IsVisible;

        public void Setup(InputConfig inputConfig, TouchControls touch)
        {
            config = inputConfig;
            touchControls = touch;
        }

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _lookMouse = new InputAction("LookMouse", InputActionType.Value, "<Mouse>/delta", expectedControlType: "Vector2");
            _lookStick = new InputAction("LookStick", InputActionType.Value, "<Gamepad>/rightStick", expectedControlType: "Vector2");

            _jump = new InputAction("Jump", InputActionType.Button, "<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _dodge = new InputAction("Dodge", InputActionType.Button, "<Keyboard>/leftCtrl");
            _dodge.AddBinding("<Keyboard>/q");
            _dodge.AddBinding("<Gamepad>/buttonEast");

            _sprint = new InputAction("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            _sprint.AddBinding("<Gamepad>/leftStickPress");

            _unlockCursor = new InputAction("UnlockCursor", InputActionType.Button, "<Keyboard>/escape");
        }

        private void OnEnable()
        {
            _move.Enable(); _lookMouse.Enable(); _lookStick.Enable();
            _jump.Enable(); _dodge.Enable(); _sprint.Enable(); _unlockCursor.Enable();
        }

        private void OnDisable()
        {
            _move.Disable(); _lookMouse.Disable(); _lookStick.Disable();
            _jump.Disable(); _dodge.Disable(); _sprint.Disable(); _unlockCursor.Disable();
            Move = Vector2.zero; Look = Vector2.zero;
            JumpPressed = DodgePressed = SprintHeld = false;
            UnlockCursor();
        }

        private void OnDestroy()
        {
            _move.Dispose(); _lookMouse.Dispose(); _lookStick.Dispose();
            _jump.Dispose(); _dodge.Dispose(); _sprint.Dispose(); _unlockCursor.Dispose();
        }

        private void Update()
        {
            if (config == null) return;

            UpdateCursorLock();

            // Move
            Vector2 move = ApplyDeadZone(_move.ReadValue<Vector2>(), config.stickDeadZone);
            if (touchControls != null && touchControls.IsVisible)
            {
                Vector2 touchMove = touchControls.Joystick != null ? touchControls.Joystick.Value : Vector2.zero;
                if (touchMove.sqrMagnitude > move.sqrMagnitude) move = touchMove;
            }
            Move = Vector2.ClampMagnitude(move, 1f);

            // Look (degrees this frame)
            Vector2 look = Vector2.zero;
            if (Cursor.lockState == CursorLockMode.Locked)
                look += _lookMouse.ReadValue<Vector2>() * config.mouseDegreesPerPixel;

            Vector2 stick = ApplyDeadZone(_lookStick.ReadValue<Vector2>(), config.stickDeadZone);
            look += stick * (config.gamepadDegreesPerSecond * Time.deltaTime);

            if (touchControls != null && touchControls.IsVisible && touchControls.LookArea != null)
            {
                float dpi = Screen.dpi > 0f ? Screen.dpi : config.touchReferenceDpi;
                float dpiScale = config.touchReferenceDpi / dpi;
                look += touchControls.LookArea.ConsumeDelta() * (config.touchDegreesPerPixel * dpiScale);
            }

            if (config.invertY) look.y = -look.y;
            Look = look;

            // Buttons
            bool touchJump = false, touchDodge = false;
            if (touchControls != null && touchControls.IsVisible)
            {
                touchJump = touchControls.JumpButton != null && touchControls.JumpButton.ConsumePress();
                touchDodge = touchControls.DodgeButton != null && touchControls.DodgeButton.ConsumePress();
                if (touchControls.SprintButton != null)
                {
                    if (config.touchSprintIsToggle)
                    {
                        if (touchControls.SprintButton.ConsumePress()) _touchSprintToggled = !_touchSprintToggled;
                        touchControls.SprintButton.SetHighlighted(_touchSprintToggled);
                    }
                    else
                    {
                        _touchSprintToggled = touchControls.SprintButton.Held;
                    }
                }
            }
            else
            {
                _touchSprintToggled = false;
            }

            bool joystickFullTilt = touchControls != null && touchControls.IsVisible && touchControls.Joystick != null
                                    && touchControls.Joystick.Value.magnitude >= config.touchAutoSprintThreshold;

            JumpPressed = _jump.WasPressedThisFrame() || touchJump;
            DodgePressed = _dodge.WasPressedThisFrame() || touchDodge;
            SprintHeld = _sprint.IsPressed() || _touchSprintToggled || joystickFullTilt;
        }

        private void UpdateCursorLock()
        {
            if (TouchMode)
            {
                if (Cursor.lockState != CursorLockMode.None) UnlockCursor();
                return;
            }

            if (_unlockCursor.WasPressedThisFrame())
            {
                UnlockCursor();
                return;
            }

            Mouse mouse = Mouse.current;
            if (Cursor.lockState != CursorLockMode.Locked && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                if (!overUi)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
            }
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private static Vector2 ApplyDeadZone(Vector2 v, float deadZone)
        {
            float m = v.magnitude;
            if (m <= deadZone) return Vector2.zero;
            // Rescale so output starts at 0 just past the dead zone (keyboard values of 1 stay 1).
            float scaled = Mathf.Clamp01((m - deadZone) / (1f - deadZone));
            return v / m * scaled;
        }
    }
}
