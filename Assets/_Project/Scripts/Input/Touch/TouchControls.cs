using UnityEngine;
using UnityEngine.InputSystem;

namespace LacViet.Input.Touch
{
    /// <summary>Root of the on-screen controls. Hidden on devices without touch unless forced by config.</summary>
    public sealed class TouchControls : MonoBehaviour
    {
        [SerializeField] private InputConfig config;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private VirtualJoystick joystick;
        [SerializeField] private TouchLookArea lookArea;
        [SerializeField] private TouchButton jumpButton;
        [SerializeField] private TouchButton dodgeButton;
        [SerializeField] private TouchButton sprintButton;

        public VirtualJoystick Joystick => joystick;
        public TouchLookArea LookArea => lookArea;
        public TouchButton JumpButton => jumpButton;
        public TouchButton DodgeButton => dodgeButton;
        public TouchButton SprintButton => sprintButton;
        public bool IsVisible => visualRoot != null && visualRoot.activeInHierarchy;

        public void Setup(InputConfig inputConfig, GameObject root, VirtualJoystick stick, TouchLookArea look,
            TouchButton jump, TouchButton dodge, TouchButton sprint)
        {
            config = inputConfig;
            visualRoot = root;
            joystick = stick;
            lookArea = look;
            jumpButton = jump;
            dodgeButton = dodge;
            sprintButton = sprint;
        }

        private void Start() => RefreshVisibility();

        private void Update()
        {
            // A touchscreen can be connected later (e.g. WebGL on a tablet reports it on first touch).
            if (!IsVisible) RefreshVisibility();
        }

        public void RefreshVisibility()
        {
            if (visualRoot == null) return;
            bool show = (config != null && config.forceTouchControls)
                        || Application.isMobilePlatform
                        || Touchscreen.current != null;
            if (visualRoot.activeSelf != show) visualRoot.SetActive(show);
        }
    }
}
