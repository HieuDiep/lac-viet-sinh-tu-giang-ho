using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>Khinh công tuning: inner power (nội lực), air jumps and glide.</summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Khinh Cong Config", fileName = "KhinhCongConfig")]
    public sealed class QingGongConfig : ScriptableObject
    {
        [Header("Nội lực")]
        [Min(1f)] public float maxInnerPower = 100f;
        [Min(0f)] public float regenPerSecond = 12f;
        [Tooltip("Seconds after spending before inner power regenerates.")]
        [Min(0f)] public float regenDelay = 1.0f;

        [Header("Air jump (nhảy đôi)")]
        [Min(0)] public int airJumps = 1;
        [Min(0f)] public float airJumpCost = 25f;
        [Tooltip("Vertical speed given by an air jump (m/s).")]
        [Min(0f)] public float airJumpVelocity = 8f;
        [Tooltip("Must be airborne at least this long before an air jump (keeps coyote-time jumps from also triggering it).")]
        [Min(0f)] public float airJumpMinAirTime = 0.15f;

        [Header("Glide (bay lượn)")]
        [Tooltip("Inner power per second while gliding.")]
        [Min(0f)] public float glideCostPerSecond = 20f;
        [Tooltip("Fall speed limit while gliding (m/s, positive).")]
        [Min(0.1f)] public float glideFallSpeed = 2.5f;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (maxInnerPower <= 0f) errors.Add("maxInnerPower must be > 0");
            if (airJumps > 0 && airJumpCost > maxInnerPower) errors.Add("airJumpCost must be <= maxInnerPower");
            if (airJumps > 0 && airJumpVelocity <= 0f) errors.Add("airJumpVelocity must be > 0");
            if (glideFallSpeed <= 0f) errors.Add("glideFallSpeed must be > 0");
            return errors;
        }
    }
}
