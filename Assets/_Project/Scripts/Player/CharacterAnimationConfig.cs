using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Player
{
    /// <summary>
    /// How movement maps to animation. Locomotion blend thresholds for jog/sprint come from MovementConfig
    /// (walkSpeed / sprintSpeed) so animation always matches the real speeds; the rest is tuned here.
    /// </summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Character Animation Config", fileName = "CharacterAnimationConfig")]
    public sealed class CharacterAnimationConfig : ScriptableObject
    {
        [Tooltip("Horizontal speed (m/s) at which the Walk clip plays at full weight. Natural walk ≈ 1.2–1.6 m/s.")]
        [Min(0.1f)] public float walkClipSpeed = 1.4f;

        [Tooltip("Damping time (s) for the Speed parameter, smooths start/stop blends.")]
        [Min(0f)] public float speedDampTime = 0.08f;

        [Tooltip("Speeds below this (m/s) are sent as 0 so the idle pose doesn't jitter.")]
        [Min(0f)] public float idleSpeedEpsilon = 0.05f;

        [Tooltip("Airborne vertical speed (m/s, negative = falling) below which walking off a ledge plays the fall loop.")]
        public float fallStartVerticalSpeed = -2.5f;

        [Tooltip("Roll clip is time-scaled to last this many dodge durations (1 = exactly the dash).")]
        [Range(0.5f, 3f)] public float rollLengthInDodges = 1.6f;

        [Tooltip("Normalized time at which Jump_Land hands back to locomotion.")]
        [Range(0.1f, 1f)] public float landExitTime = 0.45f;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (fallStartVerticalSpeed >= 0f) errors.Add("fallStartVerticalSpeed must be negative");
            if (walkClipSpeed <= 0f) errors.Add("walkClipSpeed must be positive");
            return errors;
        }
    }
}
