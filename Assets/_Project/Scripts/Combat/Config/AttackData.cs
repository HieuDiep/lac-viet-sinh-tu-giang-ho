using System;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>One swing: timing (windup → active → recovery), reach and damage.</summary>
    [Serializable]
    public sealed class AttackData
    {
        public string name = "Chém";
        [Min(0f)] public float damage = 12f;
        [Tooltip("Seconds before the hit frames start (telegraph; opponents can react).")]
        [Min(0f)] public float windup = 0.3f;
        [Tooltip("Seconds during which the swing can hit.")]
        [Min(0.01f)] public float active = 0.12f;
        [Tooltip("Seconds after the hit frames; the next combo step can cancel this phase.")]
        [Min(0f)] public float recovery = 0.3f;
        [Tooltip("Reach in metres from the attack origin.")]
        [Min(0.1f)] public float range = 2f;
        [Tooltip("Horizontal arc of the swing in degrees.")]
        [Range(1f, 360f)] public float arcDegrees = 100f;
        [Min(0f)] public float staminaCost = 8f;
        [Tooltip("Stun on the defender after a clean hit (seconds).")]
        [Min(0f)] public float hitStun = 0.3f;

        public float TotalDuration => windup + active + recovery;

        public AttackData Clone() => (AttackData)MemberwiseClone();
    }
}
