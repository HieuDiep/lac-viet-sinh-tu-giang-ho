using LacViet.Core;

namespace LacViet.Combat
{
    /// <summary>Defender state at the moment a hit lands.</summary>
    public struct DefenseState
    {
        public bool Blocking;
        public bool ParryWindow;
        /// <summary>The attacker is inside the defender's block arc.</summary>
        public bool FacingAttacker;
        public bool Invulnerable;
        public float Stamina;
    }

    public struct DamageOutcome
    {
        public DamageResult Result;
        /// <summary>Damage to apply to health/armour.</summary>
        public float Damage;
        public float StaminaCost;
        public float DefenderStun;
        public float AttackerStun;
    }

    /// <summary>Pure combat resolution: no Unity objects, reusable on a dedicated server (M5).</summary>
    public static class DamageCalculator
    {
        public static DamageOutcome Resolve(DamageInfo hit, DefenseState defense, CombatConfig config)
        {
            var o = new DamageOutcome();
            if (hit.Amount <= 0f)
            {
                o.Result = DamageResult.Ignored;
                return o;
            }

            if (hit.Unblockable)
            {
                o.Result = DamageResult.Hit;
                o.Damage = hit.Amount;
                o.DefenderStun = hit.HitStun;
                return o;
            }

            if (defense.Invulnerable)
            {
                o.Result = DamageResult.Dodged;
                return o;
            }

            if (defense.Blocking && defense.FacingAttacker)
            {
                if (defense.ParryWindow && (!hit.Heavy || config.heavyCanBeParried))
                {
                    o.Result = DamageResult.Parried;
                    o.AttackerStun = config.parryStunSeconds;
                    return o;
                }

                float reduction = hit.Heavy ? config.heavyBlockDamageReduction : config.blockDamageReduction;
                float cost = hit.Amount * config.blockStaminaPerDamage;
                if (defense.Stamina >= cost)
                {
                    o.Result = DamageResult.Blocked;
                    o.Damage = hit.Amount * (1f - reduction);
                    o.StaminaCost = cost;
                    o.DefenderStun = config.blockStunSeconds;
                    return o;
                }

                o.Result = DamageResult.GuardBroken;
                o.Damage = hit.Amount;
                o.StaminaCost = defense.Stamina;
                o.DefenderStun = config.guardBreakStunSeconds;
                return o;
            }

            o.Result = DamageResult.Hit;
            o.Damage = hit.Amount;
            o.DefenderStun = hit.HitStun;
            return o;
        }
    }
}
