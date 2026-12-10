using UnityEngine;

namespace LacViet.Input
{
    /// <summary>Look sensitivity and input feel. Tuning lives here, not in code.</summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Input Config", fileName = "InputConfig")]
    public sealed class InputConfig : ScriptableObject
    {
        [Tooltip("Degrees of camera rotation per pixel of mouse movement.")]
        [Min(0.001f)] public float mouseDegreesPerPixel = 0.12f;

        [Tooltip("Degrees of camera rotation per pixel of touch drag (scaled by DPI reference below).")]
        [Min(0.001f)] public float touchDegreesPerPixel = 0.18f;

        [Tooltip("Reference DPI for touch sensitivity, so high-DPI phones feel the same as low-DPI ones.")]
        [Min(1f)] public float touchReferenceDpi = 160f;

        [Tooltip("Gamepad right stick rotation speed in degrees per second at full tilt.")]
        [Min(1f)] public float gamepadDegreesPerSecond = 180f;

        [Tooltip("Stick values below this are treated as zero.")]
        [Range(0f, 0.5f)] public float stickDeadZone = 0.15f;

        public bool invertY;

        [Tooltip("Touch sprint button toggles instead of needing to be held.")]
        public bool touchSprintIsToggle = true;

        [Tooltip("Pushing the touch joystick at least this far sprints automatically (set above 1 to disable).")]
        [Min(0f)] public float touchAutoSprintThreshold = 0.95f;

        [Tooltip("Show on-screen touch controls in the Editor and on desktop (for testing).")]
        public bool forceTouchControls;
    }
}
