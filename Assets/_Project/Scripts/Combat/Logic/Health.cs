using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>Health + armour. Armour absorbs a fixed fraction of each hit until it is depleted.</summary>
    public sealed class Health
    {
        private readonly float _absorbFraction;

        public Health(float maxHealth, float maxArmor, float startArmor, float armorAbsorbFraction)
        {
            Max = Mathf.Max(1f, maxHealth);
            MaxArmor = Mathf.Max(0f, maxArmor);
            _absorbFraction = Mathf.Clamp01(armorAbsorbFraction);
            Current = Max;
            Armor = Mathf.Clamp(startArmor, 0f, MaxArmor);
        }

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float MaxArmor { get; private set; }
        public float Armor { get; private set; }
        public bool IsAlive => Current > 0f;
        public float Fraction => Current / Max;

        /// <summary>Applies damage; returns health actually lost.</summary>
        public float ApplyDamage(float amount, bool bypassArmor = false)
        {
            if (!IsAlive || amount <= 0f) return 0f;
            float absorbed = bypassArmor ? 0f : Mathf.Min(Armor, amount * _absorbFraction);
            Armor -= absorbed;
            float lost = Mathf.Min(Current, amount - absorbed);
            Current -= lost;
            if (Current < 1e-4f) Current = 0f;
            return lost;
        }

        public void Heal(float amount)
        {
            if (!IsAlive || amount <= 0f) return;
            Current = Mathf.Min(Max, Current + amount);
        }

        public void AddArmor(float amount)
        {
            if (amount <= 0f) return;
            Armor = Mathf.Min(MaxArmor, Armor + amount);
        }

        public void Reset(float startArmor)
        {
            Current = Max;
            Armor = Mathf.Clamp(startArmor, 0f, MaxArmor);
        }
    }
}
