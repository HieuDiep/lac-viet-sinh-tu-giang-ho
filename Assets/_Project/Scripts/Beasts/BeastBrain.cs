using UnityEngine;

namespace LacViet.Beasts
{
    public enum BeastState { Roam, Chase, Attack, Flee, Return, Dead }

    public struct BeastPerception
    {
        public bool IsAlive;
        public Vector3 Position;
        public Vector3 Home;
        public float Speed;
        public float HealthFraction;
        /// <summary>Attacking or stunned: cannot start a new attack.</summary>
        public bool IsBusy;
        /// <summary>Took damage this tick.</summary>
        public bool WasHit;
        public bool HasTarget;
        public Vector3 TargetPosition;
        /// <summary>Opening reach of the beast's attack (m).</summary>
        public float AttackReach;
    }

    public struct BeastIntent
    {
        /// <summary>World-space horizontal move, magnitude 0..1.</summary>
        public Vector3 Move;
        public bool Sprint;
        public bool Attack;
        public bool Heavy;
        public Vector3 Aim;
    }

    /// <summary>
    /// Wild beast behaviour as pure C# (testable, server-ready): roam the den's territory, react by temperament
    /// (hunt, defend territory, flee), give up when dragged too far from the den, run when badly hurt.
    /// Never stands still longer than <see cref="BeastConfig.maxIdleSeconds"/>.
    /// </summary>
    public sealed class BeastBrain
    {
        private readonly BeastConfig _cfg;
        private readonly System.Random _rng;

        private Vector3 _dest;
        private bool _hasDest;
        private float _destTimer;
        private float _pause;
        private float _attackTimer;
        private float _provoked;
        private float _fleeLeft;
        private bool _lowHealthFled;
        private bool _returning;
        private float _stuck;
        private float _idle;

        public BeastBrain(BeastConfig config, int seed)
        {
            _cfg = config;
            _rng = new System.Random(seed);
            _attackTimer = Range(0f, config.attackIntervalMin);
        }

        public BeastState State { get; private set; }
        public float IdleTime => _idle;
        public bool IsProvoked => _provoked > 0f;

        public void Reset()
        {
            State = BeastState.Roam;
            _hasDest = false;
            _pause = 0f;
            _provoked = 0f;
            _fleeLeft = 0f;
            _lowHealthFled = false;
            _returning = false;
            _stuck = 0f;
            _idle = 0f;
        }

        public BeastIntent Tick(float dt, BeastPerception p)
        {
            var it = new BeastIntent();
            if (!p.IsAlive)
            {
                State = BeastState.Dead;
                return it;
            }
            if (State == BeastState.Dead) Reset();

            if (_provoked > 0f) _provoked -= dt;
            if (_fleeLeft > 0f) _fleeLeft -= dt;
            if (_attackTimer > 0f) _attackTimer -= dt;
            if (p.WasHit) _provoked = _cfg.provokedMemory;

            Vector3 fromHome = Flat(p.Position - p.Home);
            Vector3 toTarget = Flat(p.TargetPosition - p.Position);
            float targetDist = toTarget.magnitude;
            Vector3 targetDir = targetDist > 1e-3f ? toTarget / targetDist : Vector3.zero;

            // Run when badly hurt (once per life), or when timid and threatened.
            if (!_cfg.isBoss && !_lowHealthFled && p.HealthFraction <= _cfg.fleeHealthFraction && p.HasTarget)
            {
                _lowHealthFled = true;
                _fleeLeft = _cfg.fleeDuration;
            }
            if (_cfg.temperament == BeastTemperament.Timid && p.HasTarget && targetDist <= _cfg.aggroRange && _fleeLeft <= 0f
                && !(_provoked > 0f && targetDist <= p.AttackReach * _cfg.attackRangeFactor))
                _fleeLeft = _cfg.fleeDuration * 0.5f;

            // Leash: too far from the den → walk home, forget the fight.
            if (fromHome.magnitude > _cfg.leashRange) _returning = true;
            if (_returning && fromHome.magnitude <= _cfg.territoryRadius * 0.5f) _returning = false;

            if (_returning)
            {
                State = BeastState.Return;
                it.Move = fromHome.sqrMagnitude > 1e-4f ? -fromHome.normalized : Vector3.zero;
                it.Sprint = true;
                _provoked = 0f;
            }
            else if (_fleeLeft > 0f && p.HasTarget)
            {
                State = BeastState.Flee;
                Vector3 away = -targetDir;
                // Bias back toward the den so fleeing beasts do not run off the map.
                Vector3 home = fromHome.sqrMagnitude > 1e-4f ? -fromHome.normalized : Vector3.zero;
                Vector3 m = away + home * Mathf.Clamp01(fromHome.magnitude / _cfg.leashRange);
                it.Move = m.sqrMagnitude > 1e-4f ? m.normalized : away;
                it.Sprint = true;
            }
            else if (p.HasTarget && Engages(p, targetDist))
            {
                it.Aim = targetDir;
                float reach = Mathf.Max(0.5f, p.AttackReach) * _cfg.attackRangeFactor;
                if (targetDist <= reach)
                {
                    State = BeastState.Attack;
                    if (!p.IsBusy && _attackTimer <= 0f)
                    {
                        if (_rng.NextDouble() < _cfg.heavyChance) it.Heavy = true;
                        else it.Attack = true;
                        _attackTimer = Range(_cfg.attackIntervalMin, _cfg.attackIntervalMax);
                    }
                    // Circle slowly between attacks instead of freezing in place.
                    if (!p.IsBusy) it.Move = new Vector3(-targetDir.z, 0f, targetDir.x) * 0.3f;
                }
                else
                {
                    State = BeastState.Chase;
                    it.Move = targetDir;
                    it.Sprint = true;
                }
            }
            else
            {
                State = BeastState.Roam;
                Roam(dt, p, ref it);
            }

            HandleStuckAndIdle(dt, p, ref it);
            return it;
        }

        private bool Engages(BeastPerception p, float targetDist)
        {
            if (targetDist > _cfg.loseRange) return false;
            switch (_cfg.temperament)
            {
                case BeastTemperament.Aggressive:
                    return targetDist <= _cfg.aggroRange || _provoked > 0f;
                case BeastTemperament.Territorial:
                    return _provoked > 0f || Flat(p.TargetPosition - p.Home).magnitude <= _cfg.territoryRadius * 0.6f;
                default: // Timid: only fights back when hit at close range
                    return _provoked > 0f && targetDist <= Mathf.Max(0.5f, p.AttackReach) * _cfg.attackRangeFactor * 1.5f;
            }
        }

        private void Roam(float dt, BeastPerception p, ref BeastIntent it)
        {
            if (_pause > 0f)
            {
                _pause -= dt;
                return;
            }
            if (!_hasDest)
            {
                float a = (float)(_rng.NextDouble() * Mathf.PI * 2f);
                float r = (float)(System.Math.Sqrt(_rng.NextDouble()) * _cfg.territoryRadius);
                _dest = p.Home + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                _hasDest = true;
                _destTimer = _cfg.roamTimeout;
            }
            _destTimer -= dt;
            Vector3 to = Flat(_dest - p.Position);
            if (to.magnitude < 0.8f || _destTimer <= 0f)
            {
                _hasDest = false;
                _pause = Range(0f, _cfg.roamPauseMax);
                return;
            }
            it.Move = to.normalized * _cfg.roamMoveScale;
        }

        private void HandleStuckAndIdle(float dt, BeastPerception p, ref BeastIntent it)
        {
            bool wantsMove = it.Move.sqrMagnitude > 0.01f;
            bool moving = p.Speed > 0.2f;

            if (wantsMove && !moving && !p.IsBusy && State != BeastState.Attack)
            {
                _stuck += dt;
                if (_stuck >= _cfg.stuckTime)
                {
                    _stuck = 0f;
                    _hasDest = false; // pick another roam point
                    it.Move = RotateY(it.Move, Range(60f, 120f) * (_rng.NextDouble() < 0.5 ? -1f : 1f));
                }
            }
            else _stuck = 0f;

            bool acting = moving || wantsMove || it.Attack || it.Heavy || p.IsBusy;
            _idle = acting ? 0f : _idle + dt;
            if (_idle >= _cfg.maxIdleSeconds)
            {
                _pause = 0f;
                _hasDest = false;
                _idle = 0f;
            }
        }

        private float Range(float a, float b) => a + (float)_rng.NextDouble() * (b - a);

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private static Vector3 RotateY(Vector3 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c);
        }
    }
}
