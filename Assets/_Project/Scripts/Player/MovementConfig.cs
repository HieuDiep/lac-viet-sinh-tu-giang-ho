using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Player
{
    /// <summary>All movement tuning for a character. No balance numbers live in motor code.</summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Movement Config", fileName = "MovementConfig")]
    public sealed class MovementConfig : ScriptableObject
    {
        [Header("Ground speed (m/s)")]
        [Min(0f)] public float walkSpeed = 3.5f;
        [Min(0f)] public float sprintSpeed = 6.5f;
        [Tooltip("Horizontal acceleration on the ground (m/s²).")]
        [Min(0.01f)] public float groundAcceleration = 40f;
        [Tooltip("Horizontal deceleration on the ground when there is no input (m/s²).")]
        [Min(0.01f)] public float groundDeceleration = 50f;
        [Tooltip("Fraction of ground acceleration available in the air.")]
        [Range(0f, 1f)] public float airControl = 0.35f;
        [Tooltip("How fast the body turns to face the move direction (deg/s).")]
        [Min(1f)] public float turnSpeedDegrees = 900f;

        [Header("Jump")]
        [Tooltip("Apex height of a jump in metres.")]
        [Min(0.01f)] public float jumpHeight = 1.4f;
        [Tooltip("Gravity in m/s² (positive number, applied downwards).")]
        [Min(0.01f)] public float gravity = 25f;
        [Min(0.01f)] public float maxFallSpeed = 40f;
        [Tooltip("Small downward speed kept while grounded so slopes and steps stay grounded.")]
        [Min(0f)] public float groundStickSpeed = 2f;
        [Tooltip("Seconds after leaving a ledge during which a jump is still allowed.")]
        [Min(0f)] public float coyoteTime = 0.12f;
        [Tooltip("Seconds a jump press is remembered before landing.")]
        [Min(0f)] public float jumpBufferTime = 0.15f;

        [Header("Dodge")]
        [Min(0.01f)] public float dodgeDistance = 4f;
        [Min(0.01f)] public float dodgeDuration = 0.35f;
        [Min(0f)] public float dodgeCooldown = 0.8f;
        [Tooltip("Invulnerability window start, seconds after dodge start.")]
        [Min(0f)] public float dodgeInvulnerableStart = 0.05f;
        [Tooltip("Invulnerability window end, seconds after dodge start.")]
        [Min(0f)] public float dodgeInvulnerableEnd = 0.25f;
        public bool canDodgeInAir;

        [Header("Character controller shape")]
        [Min(0.5f)] public float height = 1.8f;
        [Min(0.1f)] public float radius = 0.35f;
        [Range(0f, 89f)] public float slopeLimit = 45f;
        [Min(0f)] public float stepOffset = 0.35f;
        [Min(0.001f)] public float skinWidth = 0.04f;

        /// <summary>Vertical take-off speed that reaches exactly <see cref="jumpHeight"/>.</summary>
        public float JumpVelocity => MovementMath.JumpVelocity(jumpHeight, gravity);

        /// <summary>Returns human readable problems; empty means valid.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (walkSpeed <= 0f) errors.Add("walkSpeed must be > 0");
            if (sprintSpeed < walkSpeed) errors.Add("sprintSpeed must be >= walkSpeed");
            if (jumpHeight <= 0f) errors.Add("jumpHeight must be > 0");
            if (gravity <= 0f) errors.Add("gravity must be > 0");
            if (dodgeDuration <= 0f) errors.Add("dodgeDuration must be > 0");
            if (dodgeDistance <= 0f) errors.Add("dodgeDistance must be > 0");
            if (dodgeInvulnerableEnd < dodgeInvulnerableStart) errors.Add("dodgeInvulnerableEnd must be >= dodgeInvulnerableStart");
            if (dodgeInvulnerableEnd > dodgeDuration) errors.Add("dodgeInvulnerableEnd must be <= dodgeDuration");
            if (radius * 2f > height) errors.Add("height must be >= 2 * radius");
            if (stepOffset >= height) errors.Add("stepOffset must be < height");
            if (skinWidth >= radius) errors.Add("skinWidth must be < radius");
            return errors;
        }
    }
}
