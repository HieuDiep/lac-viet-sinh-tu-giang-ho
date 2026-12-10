using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>A regenerating resource (stamina, inner power). Regeneration pauses briefly after spending.</summary>
    public sealed class ResourcePool
    {
        private float _delayLeft;

        public ResourcePool(float max, float regenPerSecond, float regenDelay)
        {
            Max = Mathf.Max(0f, max);
            RegenPerSecond = Mathf.Max(0f, regenPerSecond);
            RegenDelay = Mathf.Max(0f, regenDelay);
            Current = Max;
        }

        public float Max { get; private set; }
        public float Current { get; private set; }
        public float RegenPerSecond { get; private set; }
        public float RegenDelay { get; private set; }
        public float Fraction => Max > 0f ? Current / Max : 0f;
        public bool IsEmpty => Current <= 0f;

        public bool Has(float amount) => Current >= amount;

        /// <summary>Spends only if the full amount is available.</summary>
        public bool TrySpend(float amount)
        {
            if (amount < 0f || Current < amount) return false;
            Spend(amount);
            return true;
        }

        /// <summary>Spends up to the amount (clamped at zero) and pauses regeneration.</summary>
        public void Spend(float amount)
        {
            if (amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount);
            _delayLeft = RegenDelay;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            if (_delayLeft > 0f)
            {
                _delayLeft -= dt;
                if (_delayLeft > 0f) return;
                dt = -_delayLeft; // only the time left after the delay regenerates
                _delayLeft = 0f;
            }
            Current = Mathf.Min(Max, Current + RegenPerSecond * dt);
        }

        public void Refill()
        {
            Current = Max;
            _delayLeft = 0f;
        }
    }
}
