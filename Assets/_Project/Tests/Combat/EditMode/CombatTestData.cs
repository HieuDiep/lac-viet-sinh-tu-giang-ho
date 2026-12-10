using LacViet.Combat;
using UnityEngine;

namespace LacViet.Tests
{
    /// <summary>Configs with explicit numbers so tests do not depend on tuned defaults.</summary>
    public static class CombatTestData
    {
        public const float Dt = 1f / 60f;

        public static AttackData Attack(float damage, float windup, float active, float recovery, float cost = 0f)
        {
            return new AttackData
            {
                name = "test", damage = damage, windup = windup, active = active, recovery = recovery,
                range = 2f, arcDegrees = 90f, staminaCost = cost, hitStun = 0.3f,
            };
        }

        /// <summary>3-step combo: each step 0.2 windup, 0.1 active, 0.3 recovery. Heavy: 0.5/0.1/0.4.</summary>
        public static WeaponConfig Weapon()
        {
            var w = ScriptableObject.CreateInstance<WeaponConfig>();
            w.weaponId = "test";
            w.combo = new[]
            {
                Attack(10f, 0.2f, 0.1f, 0.3f, 10f),
                Attack(12f, 0.2f, 0.1f, 0.3f, 10f),
                Attack(20f, 0.2f, 0.1f, 0.3f, 10f),
            };
            w.heavy = Attack(30f, 0.5f, 0.1f, 0.4f, 25f);
            return w;
        }

        public static CombatConfig Combat()
        {
            var c = ScriptableObject.CreateInstance<CombatConfig>();
            c.maxHealth = 100f;
            c.maxArmor = 50f;
            c.startArmor = 0f;
            c.armorAbsorbFraction = 0.5f;
            c.maxStamina = 100f;
            c.blockDamageReduction = 0.8f;
            c.heavyBlockDamageReduction = 0.4f;
            c.blockStaminaPerDamage = 1f;
            c.blockStunSeconds = 0.1f;
            c.guardBreakStunSeconds = 1f;
            c.parryWindow = 0.2f;
            c.parryCooldown = 0.6f;
            c.parryStunSeconds = 1.2f;
            c.heavyCanBeParried = true;
            c.inputBufferTime = 0.2f;
            c.comboContinueWindow = 0.3f;
            return c;
        }

        public static QingGongConfig QingGong()
        {
            var q = ScriptableObject.CreateInstance<QingGongConfig>();
            q.maxInnerPower = 100f;
            q.regenPerSecond = 10f;
            q.regenDelay = 1f;
            q.airJumps = 1;
            q.airJumpCost = 30f;
            q.airJumpVelocity = 8f;
            q.airJumpMinAirTime = 0.15f;
            q.glideCostPerSecond = 20f;
            q.glideFallSpeed = 2.5f;
            return q;
        }
    }
}
