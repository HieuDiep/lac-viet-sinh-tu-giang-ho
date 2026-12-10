using UnityEngine;

namespace LacViet.Player
{
    /// <summary>Dodge timing: constant-speed dash over a fixed duration, cooldown and invulnerability window.</summary>
    public sealed class DodgeState
    {
        private readonly float _distance;
        private readonly float _duration;
        private readonly float _cooldown;
        private readonly float _invulnStart;
        private readonly float _invulnEnd;

        private float _elapsed = float.PositiveInfinity;
        private float _cooldownLeft;

        public DodgeState(float distance, float duration, float cooldown, float invulnerableStart, float invulnerableEnd)
        {
            _distance = distance;
            _duration = Mathf.Max(0.0001f, duration);
            _cooldown = cooldown;
            _invulnStart = invulnerableStart;
            _invulnEnd = invulnerableEnd;
        }

        public bool IsActive => _elapsed < _duration;
        public bool IsInvulnerable => IsActive && _elapsed >= _invulnStart && _elapsed < _invulnEnd;
        public float CooldownRemaining => Mathf.Max(0f, _cooldownLeft);
        public Vector3 Direction { get; private set; }

        /// <summary>Speed during the dash so that <see cref="_distance"/> is covered in <see cref="_duration"/>.</summary>
        public float Speed => _distance / _duration;

        public bool CanStart => !IsActive && _cooldownLeft <= 0f;

        public bool TryStart(Vector3 direction)
        {
            if (!CanStart) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f) return false;
            Direction = direction.normalized;
            _elapsed = 0f;
            _cooldownLeft = _cooldown + _duration; // cooldown counts from the end of the dash
            return true;
        }

        /// <summary>
        /// Advances time. Returns the horizontal displacement the dash wants this step (zero when inactive).
        /// The final step is shortened so total distance is exact.
        /// </summary>
        public Vector3 Tick(float dt)
        {
            _cooldownLeft -= dt;
            if (!IsActive) return Vector3.zero;
            float step = Mathf.Min(dt, _duration - _elapsed);
            _elapsed += dt;
            return Direction * (Speed * step);
        }

        public void Cancel()
        {
            _elapsed = float.PositiveInfinity;
        }
    }
}
