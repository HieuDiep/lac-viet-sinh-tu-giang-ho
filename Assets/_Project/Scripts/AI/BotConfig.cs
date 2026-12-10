using System.Collections.Generic;
using UnityEngine;

namespace LacViet.AI
{
    public enum BotDifficulty { Easy, Normal, Hard }

    /// <summary>One difficulty profile. Create one asset per difficulty (Config/AI/Bot_Easy, Bot_Normal, Bot_Hard).</summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Bot Config", fileName = "BotConfig")]
    public sealed class BotConfig : ScriptableObject
    {
        public BotDifficulty difficulty = BotDifficulty.Normal;

        [Header("Perception")]
        [Min(1f)] public float detectionRange = 18f;
        [Tooltip("A target farther than this is dropped.")]
        [Min(1f)] public float loseTargetRange = 25f;
        [Tooltip("Seconds between target/pickup scans (spreads the cost of physics queries).")]
        [Min(0.02f)] public float perceptionInterval = 0.2f;
        [Min(1f)] public float pickupSearchRadius = 15f;
        [Tooltip("Unarmed bots detour to a weapon closer than this before fighting.")]
        [Min(0f)] public float weaponDetourDistance = 10f;

        [Header("Reaction & defence")]
        [Tooltip("Seconds between seeing an enemy wind up and reacting.")]
        [Min(0f)] public float reactionTime = 0.3f;
        [Tooltip("Random extra reaction time, 0..this (s).")]
        [Min(0f)] public float reactionJitter = 0.1f;
        [Range(0f, 1f)] public float blockChance = 0.45f;
        [Range(0f, 1f)] public float dodgeChance = 0.15f;
        [Tooltip("How long a reactive block is held (s).")]
        [Min(0.05f)] public float blockHoldTime = 0.6f;

        [Header("Offence")]
        [Tooltip("Engage when the target is within this multiple of the weapon's opening range.")]
        [Min(0.5f)] public float engageRangeFactor = 1.6f;
        [Tooltip("Preferred distance as a multiple of the opening range.")]
        [Range(0.3f, 1.2f)] public float preferredRangeFactor = 0.8f;
        [Min(0f)] public float attackIntervalMin = 0.6f;
        [Min(0f)] public float attackIntervalMax = 1.6f;
        [Tooltip("Maximum light presses in a row (combo length the bot tries).")]
        [Min(1)] public int maxComboPresses = 3;
        [Tooltip("Seconds between presses while comboing.")]
        [Min(0.05f)] public float comboPressInterval = 0.45f;
        [Range(0f, 1f)] public float heavyChance = 0.15f;
        [Tooltip("Heavy chance used when the target is blocking (heavy attacks break guards more).")]
        [Range(0f, 1f)] public float heavyChanceVsBlock = 0.5f;

        [Header("Movement")]
        [Tooltip("Switch strafe direction every this many seconds (random 0.5x..1.5x).")]
        [Min(0.2f)] public float strafeSwitchTime = 1.5f;
        [Tooltip("Sprint toward the target when farther than this (m).")]
        [Min(0f)] public float sprintDistance = 8f;
        [Min(1f)] public float wanderRadius = 14f;
        [Tooltip("Longest pause at a wander point (s). Must stay below maxIdleSeconds.")]
        [Min(0f)] public float wanderPauseMax = 1.0f;
        [Tooltip("Give up on a wander point after this many seconds.")]
        [Min(1f)] public float wanderTimeout = 8f;

        [Header("Retreat")]
        [Range(0f, 1f)] public float retreatHealthFraction = 0.25f;
        [Min(0f)] public float retreatDuration = 3f;
        [Tooltip("Cannot retreat again for this long after a retreat ends (s).")]
        [Min(0f)] public float retreatCooldown = 8f;

        [Header("Anti-idle / anti-stuck")]
        [Tooltip("A bot may never stand still longer than this (GAME_DESIGN §5).")]
        [Min(0.5f)] public float maxIdleSeconds = 2.5f;
        [Tooltip("Below this horizontal speed (m/s) the bot counts as not moving.")]
        [Min(0.01f)] public float stuckSpeedThreshold = 0.3f;
        [Tooltip("Wanting to move but not moving for this long triggers a detour (s).")]
        [Min(0.1f)] public float stuckTime = 0.8f;
        [Min(0.1f)] public float detourDuration = 1.0f;
        [Tooltip("Obstacle look-ahead for steering (m).")]
        [Min(0.2f)] public float avoidDistance = 1.5f;
        [Tooltip("Radius of the obstacle probe (m).")]
        [Min(0.05f)] public float avoidProbeRadius = 0.3f;
        [Tooltip("Height of the obstacle probe above the feet (m); above step height so stairs are not obstacles.")]
        [Min(0.1f)] public float avoidProbeHeight = 0.7f;
        [Tooltip("Keep walking around an obstacle on the chosen side for at least this long (s); stops oscillation.")]
        [Min(0f)] public float avoidCommitTime = 0.75f;

        [Tooltip("Random seed offset; bots add their own index so they do not act in sync.")]
        public int seed = 1234;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (loseTargetRange < detectionRange) errors.Add("loseTargetRange must be >= detectionRange");
            if (attackIntervalMax < attackIntervalMin) errors.Add("attackIntervalMax must be >= attackIntervalMin");
            if (wanderPauseMax >= maxIdleSeconds) errors.Add("wanderPauseMax must be < maxIdleSeconds");
            if (stuckTime >= maxIdleSeconds) errors.Add("stuckTime must be < maxIdleSeconds");
            if (blockChance + dodgeChance > 1f) errors.Add("blockChance + dodgeChance must be <= 1");
            return errors;
        }

        /// <summary>Applies the preset numbers for a difficulty (used by the scene builder to create the three assets).</summary>
        public void ApplyPreset(BotDifficulty d)
        {
            difficulty = d;
            switch (d)
            {
                case BotDifficulty.Easy:
                    reactionTime = 0.55f; reactionJitter = 0.2f; blockChance = 0.2f; dodgeChance = 0.1f;
                    attackIntervalMin = 1.2f; attackIntervalMax = 2.4f; maxComboPresses = 2; heavyChance = 0.05f; heavyChanceVsBlock = 0.2f;
                    detectionRange = 14f; loseTargetRange = 20f;
                    break;
                case BotDifficulty.Normal:
                    reactionTime = 0.3f; reactionJitter = 0.1f; blockChance = 0.45f; dodgeChance = 0.15f;
                    attackIntervalMin = 0.6f; attackIntervalMax = 1.6f; maxComboPresses = 3; heavyChance = 0.15f; heavyChanceVsBlock = 0.5f;
                    detectionRange = 18f; loseTargetRange = 25f;
                    break;
                case BotDifficulty.Hard:
                    reactionTime = 0.18f; reactionJitter = 0.05f; blockChance = 0.65f; dodgeChance = 0.2f;
                    attackIntervalMin = 0.35f; attackIntervalMax = 1.0f; maxComboPresses = 3; heavyChance = 0.2f; heavyChanceVsBlock = 0.7f;
                    detectionRange = 22f; loseTargetRange = 30f;
                    break;
            }
        }
    }
}
