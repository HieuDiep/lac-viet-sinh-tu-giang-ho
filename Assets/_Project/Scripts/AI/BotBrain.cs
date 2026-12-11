using UnityEngine;

namespace LacViet.AI
{
    public enum BotState { Wander, SeekWeapon, Chase, Fight, Retreat, Dead }

    /// <summary>What the bot knows this tick. Filled by BotController (or by tests).</summary>
    public struct BotPerception
    {
        public bool IsAlive;
        public Vector3 Position;
        /// <summary>Measured horizontal speed (m/s).</summary>
        public float Speed;
        public float HealthFraction;
        /// <summary>Attacking or stunned: movement is locked by combat, so not "idle".</summary>
        public bool IsBusy;
        public bool HasWeapon;
        /// <summary>Reach of the first combo step of the equipped weapon.</summary>
        public float OpeningRange;

        public bool HasTarget;
        public Vector3 TargetPosition;
        public bool TargetWindingUp;
        /// <summary>Target is in windup or hit frames of a swing (the swing can still be blocked).</summary>
        public bool TargetAttackCommitted;
        public bool TargetBlocking;

        public bool HasPickup;
        public Vector3 PickupPosition;
        /// <summary>Distance at which Interact picks the weapon up.</summary>
        public float PickupReach;
    }

    /// <summary>Button/stick intent for one tick. Move is world-space, magnitude ≤ 1.</summary>
    public struct BotIntent
    {
        public Vector3 Move;
        public bool Sprint;
        public bool Attack;
        public bool Heavy;
        public bool Block;
        public bool Dodge;
        public bool Jump;
        public bool Interact;
        public Vector3 Aim;
    }

    /// <summary>
    /// Bot decision making (pure C#, deterministic for a given seed).
    /// Wander/SeekWeapon → Chase → Fight (attack, combo, block/dodge after a human-like reaction time, strafe) → Retreat when weak.
    /// Never stands still longer than <see cref="BotConfig.maxIdleSeconds"/>; detours when stuck.
    /// </summary>
    public sealed class BotBrain
    {
        private readonly BotConfig _cfg;
        private readonly System.Random _rng;
        private readonly Vector3 _home;

        private Vector3 _dest;
        private bool _hasDest;
        private float _destTimer;
        private float _pauseLeft;

        private float _attackTimer;
        private int _comboPressesLeft;
        private float _comboPressTimer;
        private float _strafeTimer;
        private float _strafeSign = 1f;

        private bool _prevTargetWindup;
        private bool _reactionPending;
        private float _reactionLeft;
        private float _blockLeft;

        private float _retreatLeft;
        private float _retreatCooldown;

        private float _stuckTime;
        private float _detourLeft;
        private Vector3 _detourDir;

        public BotBrain(BotConfig config, int seed, Vector3 home)
        {
            _cfg = config;
            _rng = new System.Random(seed);
            _home = home;
            _attackTimer = Range(0f, config.attackIntervalMin);
            _strafeSign = _rng.NextDouble() < 0.5 ? -1f : 1f;
        }

        public BotState State { get; private set; }
        /// <summary>Seconds the bot has been standing still without doing anything.</summary>
        public float IdleTime { get; private set; }
        public bool IsDetouring => _detourLeft > 0f;
        public Vector3 WanderDestination => _dest;

        public BotIntent Tick(float dt, BotPerception p)
        {
            var it = new BotIntent();
            if (!p.IsAlive)
            {
                State = BotState.Dead;
                return it;
            }

            _retreatCooldown -= dt;
            if (_retreatLeft > 0f) _retreatLeft -= dt;

            BotState next = SelectState(p);
            if (next != State)
            {
                State = next;
                if (next == BotState.Wander) _hasDest = false;
            }

            Vector3 toTarget = Flat(p.TargetPosition - p.Position);
            float targetDist = toTarget.magnitude;
            Vector3 targetDir = targetDist > 1e-3f ? toTarget / targetDist : Vector3.zero;
            if (p.HasTarget) it.Aim = targetDir;

            switch (State)
            {
                case BotState.Wander: Wander(dt, p, ref it); break;
                case BotState.SeekWeapon: SeekWeapon(p, ref it); break;
                case BotState.Chase:
                    it.Move = targetDir;
                    it.Sprint = targetDist > _cfg.sprintDistance;
                    break;
                case BotState.Fight: Fight(dt, p, targetDir, targetDist, ref it); break;
                case BotState.Retreat:
                    it.Move = -targetDir;
                    it.Sprint = true;
                    break;
            }

            if (p.HasTarget) Defend(dt, p, targetDir, targetDist, ref it);

            HandleStuck(dt, p, ref it);
            HandleIdle(dt, p, ref it);
            return it;
        }

        // ---------------- State selection ----------------

        private float EngageRange(BotPerception p) => Mathf.Max(0.5f, p.OpeningRange) * _cfg.engageRangeFactor;

        private BotState SelectState(BotPerception p)
        {
            if (p.HasTarget && _retreatLeft > 0f) return BotState.Retreat;

            if (p.HasTarget && p.HealthFraction <= _cfg.retreatHealthFraction && _retreatCooldown <= 0f && _cfg.retreatDuration > 0f)
            {
                _retreatLeft = _cfg.retreatDuration;
                _retreatCooldown = _cfg.retreatDuration + _cfg.retreatCooldown;
                return BotState.Retreat;
            }

            float targetDist = p.HasTarget ? Flat(p.TargetPosition - p.Position).magnitude : float.PositiveInfinity;
            float engage = EngageRange(p);

            if (!p.HasWeapon && p.HasPickup)
            {
                float pickupDist = Flat(p.PickupPosition - p.Position).magnitude;
                if (!p.HasTarget || (pickupDist <= _cfg.weaponDetourDistance && targetDist > engage))
                    return BotState.SeekWeapon;
            }

            if (p.HasTarget)
            {
                // Hysteresis: stay in Fight until the target is clearly out of range.
                float leave = State == BotState.Fight ? engage * 1.25f : engage;
                return targetDist <= leave ? BotState.Fight : BotState.Chase;
            }

            return BotState.Wander;
        }

        // ---------------- Behaviours ----------------

        private void Wander(float dt, BotPerception p, ref BotIntent it)
        {
            if (!_hasDest) PickWanderDestination(p.Position);

            if (_pauseLeft > 0f)
            {
                _pauseLeft -= dt;
                if (_pauseLeft <= 0f) PickWanderDestination(p.Position);
                return;
            }

            _destTimer += dt;
            Vector3 to = Flat(_dest - p.Position);
            if (to.magnitude < 1f || _destTimer > _cfg.wanderTimeout)
            {
                _pauseLeft = Range(0f, _cfg.wanderPauseMax);
                if (_pauseLeft <= 0f) PickWanderDestination(p.Position);
                return;
            }
            it.Move = to.normalized * 0.7f;
        }

        private void PickWanderDestination(Vector3 from)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = Range(0f, Mathf.PI * 2f);
                float r = Range(_cfg.wanderRadius * 0.3f, _cfg.wanderRadius);
                _dest = _home + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Flat(_dest - from).magnitude > 3f) break; // prefer points that make the bot actually walk
            }
            _hasDest = true;
            _destTimer = 0f;
            _pauseLeft = 0f;
        }

        private void SeekWeapon(BotPerception p, ref BotIntent it)
        {
            Vector3 to = Flat(p.PickupPosition - p.Position);
            float d = to.magnitude;
            if (d <= Mathf.Max(0.3f, p.PickupReach * 0.8f))
            {
                it.Interact = true;
                if (d > 0.2f) it.Move = to.normalized * 0.3f;
            }
            else
            {
                it.Move = to.normalized;
                it.Sprint = d > _cfg.sprintDistance;
            }
        }

        private void Fight(float dt, BotPerception p, Vector3 targetDir, float dist, ref BotIntent it)
        {
            float opening = Mathf.Max(0.5f, p.OpeningRange);
            float preferred = opening * _cfg.preferredRangeFactor;

            // Footwork
            _strafeTimer -= dt;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = _cfg.strafeSwitchTime * Range(0.5f, 1.5f);
                _strafeSign = _rng.NextDouble() < 0.5 ? -1f : 1f;
            }
            Vector3 side = Vector3.Cross(Vector3.up, targetDir) * _strafeSign;
            if (dist > opening * 0.95f) it.Move = targetDir;
            else if (dist < preferred * 0.6f) it.Move = (-targetDir + side * 0.5f).normalized;
            else it.Move = (side + targetDir * (dist - preferred) / opening).normalized * 0.6f;

            // Offence (not while holding a block)
            if (_blockLeft > 0f) return;
            _attackTimer -= dt;
            if (_comboPressesLeft > 0)
            {
                _comboPressTimer -= dt;
                if (_comboPressTimer <= 0f && dist <= opening * 1.05f)
                {
                    it.Attack = true;
                    _comboPressesLeft--;
                    _comboPressTimer = _cfg.comboPressInterval;
                }
            }
            else if (_attackTimer <= 0f && dist <= opening * 1.05f)
            {
                float heavyChance = p.TargetBlocking ? _cfg.heavyChanceVsBlock : _cfg.heavyChance;
                if (_rng.NextDouble() < heavyChance)
                {
                    it.Heavy = true;
                }
                else
                {
                    it.Attack = true;
                    _comboPressesLeft = _rng.Next(1, Mathf.Max(1, _cfg.maxComboPresses) + 1) - 1;
                    _comboPressTimer = _cfg.comboPressInterval;
                }
                _attackTimer = Range(_cfg.attackIntervalMin, _cfg.attackIntervalMax);
            }
        }

        private void Defend(float dt, BotPerception p, Vector3 targetDir, float dist, ref BotIntent it)
        {
            bool windup = p.TargetWindingUp && dist <= EngageRange(p) * 1.5f;
            if (windup && !_prevTargetWindup)
            {
                _reactionPending = true;
                _reactionLeft = _cfg.reactionTime + Range(0f, _cfg.reactionJitter);
            }
            _prevTargetWindup = windup;

            if (_reactionPending)
            {
                _reactionLeft -= dt;
                if (_reactionLeft <= 0f && !p.TargetAttackCommitted)
                {
                    // The swing we reacted to is already over: a late block would only "parry" the NEXT swing by luck
                    // (found in Unity PlayMode: slow bots parried every combo hit). React to the next telegraph instead.
                    _reactionPending = false;
                }
                else if (_reactionLeft <= 0f)
                {
                    _reactionPending = false;
                    double roll = _rng.NextDouble();
                    if (roll < _cfg.blockChance)
                    {
                        _blockLeft = _cfg.blockHoldTime;
                        _comboPressesLeft = 0;
                    }
                    else if (roll < _cfg.blockChance + _cfg.dodgeChance)
                    {
                        it.Dodge = true;
                        it.Move = Vector3.Cross(Vector3.up, targetDir) * _strafeSign;
                    }
                }
            }

            if (_blockLeft > 0f)
            {
                _blockLeft -= dt;
                it.Block = true;
                it.Attack = false;
                it.Heavy = false;
            }
        }

        // ---------------- Anti-stuck / anti-idle ----------------

        private void HandleStuck(float dt, BotPerception p, ref BotIntent it)
        {
            if (_detourLeft > 0f)
            {
                _detourLeft -= dt;
                Vector3 blend = _detourDir + it.Move * 0.25f;
                it.Move = blend.sqrMagnitude > 1e-4f ? blend.normalized : _detourDir;
                return;
            }

            bool wantsMove = it.Move.sqrMagnitude > 0.01f;
            if (wantsMove && !p.IsBusy && !it.Block && p.Speed < _cfg.stuckSpeedThreshold) _stuckTime += dt;
            else _stuckTime = 0f;

            if (_stuckTime >= _cfg.stuckTime)
            {
                _stuckTime = 0f;
                Vector3 m = Flat(it.Move).normalized;
                float sign = _rng.NextDouble() < 0.5 ? -1f : 1f;
                _detourDir = (Vector3.Cross(Vector3.up, m) * sign - m * 0.3f).normalized;
                _detourLeft = _cfg.detourDuration;
                it.Move = _detourDir;
                it.Jump = true;
                if (State == BotState.Wander) _hasDest = false;
            }
        }

        private void HandleIdle(float dt, BotPerception p, ref BotIntent it)
        {
            bool active = p.IsBusy || it.Block || it.Attack || it.Heavy || it.Dodge || it.Interact;
            if (active || p.Speed >= _cfg.stuckSpeedThreshold)
            {
                IdleTime = 0f;
                return;
            }

            IdleTime += dt;
            if (IdleTime < _cfg.maxIdleSeconds) return;

            // Watchdog: never stand still beyond the limit, whatever the state machine wanted.
            IdleTime = 0f;
            PickWanderDestination(p.Position);
            Vector3 to = Flat(_dest - p.Position);
            if (it.Move.sqrMagnitude < 0.01f && to.sqrMagnitude > 1e-4f) it.Move = to.normalized;
            it.Jump = true;
        }

        // ---------------- Helpers ----------------

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }

        private float Range(float min, float max) => min + (float)_rng.NextDouble() * (max - min);
    }
}
