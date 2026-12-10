using System;
using System.Collections.Generic;
using LacViet.Core;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>
    /// Unity adapter around the pure combat logic: health, stamina, combo, guard, stun, melee hit detection.
    /// The character's own Collider (usually the CharacterController) is its hurtbox.
    /// Hits are only applied with a clear line of sight from the attack origin, so walls stop swings.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class Fighter : MonoBehaviour, IDamageable
    {
        private static readonly List<Fighter> s_All = new List<Fighter>(32);
        /// <summary>Every enabled fighter (players and bots). Read-only; used for targeting without scene searches.</summary>
        public static IReadOnlyList<Fighter> All => s_All;

        [SerializeField] private CombatConfig config;
        [Tooltip("Weapon used when no weapon is equipped (bare hands).")]
        [SerializeField] private WeaponConfig unarmed;
        [Tooltip("Component implementing IActionInputSource (PlayerActionInput or BotController).")]
        [SerializeField] private MonoBehaviour actionInputBehaviour;
        [Tooltip("Fighters with the same team id >= 0 do not hit each other. -1 = free for all.")]
        [SerializeField] private int teamId = -1;
        [Tooltip("Disable in tests to step manually with Tick().")]
        [SerializeField] private bool autoTick = true;

        private readonly Collider[] _overlap = new Collider[32];
        private readonly RaycastHit[] _rayHits = new RaycastHit[16];
        private readonly List<IDamageable> _hitThisSwing = new List<IDamageable>(8);

        private IActionInputSource _input;
        private IMotorState _motorState;
        private Collider _hurtbox;
        private ComboController _combo;
        private GuardState _guard;
        private float _stun;
        private float _blockStun;
        private bool _initialized;
        private Quaternion _guardRotation;

        /// <summary>(attack, comboIndex, heavy)</summary>
        public event Action<AttackData, int, bool> AttackStarted;
        public event Action AttackActiveBegan;
        /// <summary>(target, result) for every target this fighter's swing reached.</summary>
        public event Action<IDamageable, DamageResult> HitLanded;
        /// <summary>Raised after an incoming hit was resolved.</summary>
        public event Action<DamageOutcome> DamageTaken;
        public event Action<float> Stunned;
        public event Action Died;
        public event Action<WeaponConfig> WeaponChanged;
        public event Action Revived;

        public CombatConfig Config => config;
        public Health Health { get; private set; }
        public ResourcePool Stamina { get; private set; }
        public WeaponConfig Weapon => _combo != null ? _combo.Weapon : unarmed;
        public WeaponConfig UnarmedWeapon => unarmed;
        public bool HasWeapon => Weapon != null && Weapon != unarmed;
        public bool IsAlive => Health != null && Health.IsAlive;
        public bool IsStunned => _stun > 0f;
        public float StunRemaining => Mathf.Max(0f, _stun);
        public bool IsBlocking => _guard != null && _guard.IsBlocking;
        public bool IsParryWindow => _guard != null && _guard.IsParryWindow;
        public bool IsAttacking => _combo != null && _combo.IsBusy;
        /// <summary>Windup/active: cannot move, block or dodge.</summary>
        public bool IsCommitted => _combo != null && _combo.IsCommitted;
        public AttackPhase AttackPhase => _combo != null ? _combo.Phase : AttackPhase.None;
        public AttackData CurrentAttack => _combo != null ? _combo.Current : null;
        public bool CurrentAttackIsHeavy => _combo != null && _combo.CurrentIsHeavy;
        public int ComboIndex => _combo != null ? _combo.ComboIndex : -1;
        public int TeamId { get => teamId; set => teamId = value; }
        public bool AutoTick { get => autoTick; set => autoTick = value; }
        public Collider Hurtbox => _hurtbox;
        public IActionInputSource ActionInput => _input;
        public bool IsDodging => _motorState != null && _motorState.IsDodging;
        /// <summary>Centre of the hurtbox (falls back to chest height).</summary>
        /// <remarks>Computed from the transform, not Collider.bounds: a motor-driven CharacterController that is toggled
        /// for teleports can report stale or empty bounds.</remarks>
        public Vector3 Center
        {
            get
            {
                var cc = _hurtbox as CharacterController;
                if (cc != null) return transform.TransformPoint(cc.center);
                if (_hurtbox != null && _hurtbox.enabled) return _hurtbox.bounds.center;
                return transform.position + Vector3.up * (config != null ? config.attackHeight : 1f);
            }
        }

        /// <summary>Horizontal radius of the body used for melee hit tests.</summary>
        public float BodyRadius
        {
            get
            {
                Vector3 s = transform.lossyScale;
                float scale = Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.z));
                var cc = _hurtbox as CharacterController;
                if (cc != null) return cc.radius * scale;
                var cap = _hurtbox as CapsuleCollider;
                if (cap != null) return cap.radius * scale;
                if (_hurtbox != null && _hurtbox.enabled) { Bounds b = _hurtbox.bounds; return Mathf.Min(b.extents.x, b.extents.z); }
                return config != null ? config.maxTargetRadius : 0.4f;
            }
        }

        public void Setup(CombatConfig combatConfig, WeaponConfig unarmedWeapon, IActionInputSource input)
        {
            config = combatConfig;
            unarmed = unarmedWeapon;
            _input = input;
            actionInputBehaviour = input as MonoBehaviour;
            Initialize();
        }

        public void SetActionInput(IActionInputSource input) => _input = input;
        public void SetMotorState(IMotorState motorState) => _motorState = motorState;

        private void Awake()
        {
            if (_input == null && actionInputBehaviour != null) _input = actionInputBehaviour as IActionInputSource;
            if (config != null && unarmed != null) Initialize();
        }

        private void OnEnable()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
        }

        private void OnDisable()
        {
            s_All.Remove(this);
        }

        private void Initialize()
        {
            _hurtbox = GetComponent<Collider>();
            Health = new Health(config.maxHealth, config.maxArmor, config.startArmor, config.armorAbsorbFraction);
            Stamina = new ResourcePool(config.maxStamina, config.staminaRegenPerSecond, config.staminaRegenDelay);
            _combo = new ComboController(unarmed, config.inputBufferTime, config.comboContinueWindow);
            _guard = new GuardState(config.parryWindow, config.parryCooldown);
            _stun = 0f;
            _initialized = true;
        }

        /// <summary>Equips a weapon (null = bare hands). Cancels the current swing.</summary>
        public void SetWeapon(WeaponConfig weapon)
        {
            if (!_initialized) return;
            WeaponConfig w = weapon != null ? weapon : unarmed;
            if (w == _combo.Weapon) return;
            _combo.SetWeapon(w);
            WeaponChanged?.Invoke(w);
        }

        public void CancelAttack()
        {
            if (_combo != null) _combo.Cancel();
        }

        public void ApplyStun(float seconds)
        {
            if (seconds <= 0f || !IsAlive) return;
            _stun = Mathf.Max(_stun, seconds);
            _combo.Cancel();
            _guard.Cancel();
            Stunned?.Invoke(seconds);
        }

        /// <summary>Restores health, stamina and state (test arenas, respawn). Does not move the character.</summary>
        public void Revive()
        {
            if (!_initialized) return;
            Health.Reset(config.startArmor);
            Stamina.Refill();
            _combo.Cancel();
            _guard.Cancel();
            _stun = 0f;
            _blockStun = 0f;
            Revived?.Invoke();
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (!_initialized || !IsAlive || dt <= 0f) return;

            if (_stun > 0f) _stun -= dt;
            if (_blockStun > 0f) _blockStun -= dt;
            bool stunned = _stun > 0f;
            Stamina.Tick(dt);

            bool light = _input != null && _input.AttackPressed;
            bool heavy = _input != null && _input.HeavyAttackPressed;
            bool wantBlock = _input != null && _input.BlockHeld;
            bool dodging = IsDodging;

            bool wasBlocking = _guard.IsBlocking;
            _guard.Tick(dt, wantBlock, !stunned && !_combo.IsCommitted && !dodging);
            if (_guard.IsBlocking && _combo.IsBusy) _combo.Cancel(); // raising the guard cancels recovery
            if (_guard.IsBlocking && !wasBlocking) _guardRotation = Quaternion.LookRotation(FlatForward(), Vector3.up);

            AttackData previous = _combo.Current;
            bool previousHeavy = _combo.CurrentIsHeavy;
            ComboTickResult r = _combo.Tick(dt, light, heavy,
                !stunned && _blockStun <= 0f && !_guard.IsBlocking && !dodging, Stamina.Current);
            // A long frame can jump over the whole active phase (Windup→Active→Recovery in one tick):
            // resolve the swing whose active phase just ended so it is never skipped.
            if (r.ActiveEnded && previous != null) DetectHits(previous, previousHeavy);

            if (r.Started)
            {
                Stamina.Spend(r.Attack.staminaCost);
                _hitThisSwing.Clear();
                FaceAttackTarget();
                AttackStarted?.Invoke(r.Attack, r.ComboIndex, r.Heavy);
            }
            if (r.ActiveBegan) AttackActiveBegan?.Invoke();

            if (_combo.Phase == AttackPhase.Active) DetectHits(_combo.Current, _combo.CurrentIsHeavy);

            if (_guard.IsBlocking) HoldGuardFacing(dt);
        }

        // ---------------- Hit detection ----------------

        private Vector3 AttackOrigin => transform.position + Vector3.up * config.attackHeight;

        private void DetectHits(AttackData attack, bool heavy)
        {
            Vector3 origin = AttackOrigin;
            Vector3 forward = transform.forward;

            // 1) Fighters: use the registry, not physics overlap. Physics.OverlapSphere does not reliably report
            //    motor-driven CharacterControllers (device run 5: bots never saw each other). Registry + math is also
            //    deterministic and server-friendly.
            IReadOnlyList<Fighter> all = s_All;
            for (int i = 0; i < all.Count; i++)
            {
                Fighter other = all[i];
                if (other == null || other == this || !other.isActiveAndEnabled || !other.IsAlive) continue;
                if (IsAlly(other) || _hitThisSwing.Contains(other)) continue;
                Vector3 point = other.Center;
                if (!MeleeHitMath.InAttackCone(origin, forward, point, attack.range, attack.arcDegrees, other.BodyRadius, config.maxHeightDifference))
                    continue;
                if (!HasLineOfSight(origin, point, other.transform)) continue;
                if (!Strike(other, attack, heavy, origin, forward, point)) return;
            }

            // 2) Other damageables (props, dummies without a Fighter): physics overlap.
            float reach = attack.range + config.maxTargetRadius;
            int count = Physics.OverlapSphereNonAlloc(origin, reach, _overlap, config.hurtboxMask, QueryTriggerInteraction.Collide);
            for (int i = 0; i < count; i++)
            {
                Collider col = _overlap[i];
                if (col == null || col == _hurtbox || col.transform.IsChildOf(transform)) continue;
                IDamageable target = col.GetComponentInParent<IDamageable>();
                if (target == null || target is Fighter || !target.IsAlive || _hitThisSwing.Contains(target)) continue;
                Bounds b = col.bounds;
                Vector3 point = b.center;
                float radius = Mathf.Min(b.extents.x, b.extents.z);
                if (!MeleeHitMath.InAttackCone(origin, forward, point, attack.range, attack.arcDegrees, radius, config.maxHeightDifference))
                    continue;
                if (!HasLineOfSight(origin, point, col.transform)) continue;
                if (!Strike(target, attack, heavy, origin, forward, point)) return;
            }
        }

        /// <summary>Applies one hit. Returns false when the swing is over (parried).</summary>
        private bool Strike(IDamageable target, AttackData attack, bool heavy, Vector3 origin, Vector3 forward, Vector3 point)
        {
            _hitThisSwing.Add(target);
            Vector3 dir = point - origin;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : forward;
            var info = new DamageInfo(attack.damage, attack.hitStun, heavy, dir, point, GetInstanceID());
            DamageResult result = target.ApplyDamage(info);
            if (result == DamageResult.Parried) ApplyStun(config.parryStunSeconds);
            HitLanded?.Invoke(target, result);
            return IsAttacking;
        }

        /// <summary>
        /// Debug only (allocates): explains, fighter by fighter, why the given attack (default: first combo step)
        /// would or would not hit from the current pose. Mirrors <see cref="DetectHits"/>.
        /// </summary>
        public string DescribeHitQuery(AttackData attack = null)
        {
            if (attack == null) attack = Weapon != null && Weapon.ComboLength > 0 ? Weapon.combo[0] : null;
            if (attack == null || config == null) return "no attack";
            var sb = new System.Text.StringBuilder();
            Vector3 origin = AttackOrigin;
            Vector3 forward = transform.forward;
            sb.Append($"origin={origin} fwd={forward} range={attack.range} arc={attack.arcDegrees} fighters={s_All.Count}");
            for (int i = 0; i < s_All.Count; i++)
            {
                Fighter other = s_All[i];
                if (other == null || other == this) continue;
                sb.Append($" | {other.name}");
                if (!other.isActiveAndEnabled) { sb.Append(" inactive"); continue; }
                if (!other.IsAlive) { sb.Append(" dead"); continue; }
                if (IsAlly(other)) { sb.Append(" ally"); continue; }
                Vector3 c = other.Center;
                Vector3 to = c - origin; to.y = 0f;
                bool cone = MeleeHitMath.InAttackCone(origin, forward, c, attack.range, attack.arcDegrees, other.BodyRadius, config.maxHeightDifference);
                sb.Append($" center={c} r={other.BodyRadius:F2} dist={to.magnitude:F2} angle={Vector3.Angle(new Vector3(forward.x, 0f, forward.z), to):F0} cone={cone} los={HasLineOfSight(origin, c, other.transform)}");
            }
            return sb.ToString();
        }

        private bool HasLineOfSight(Vector3 origin, Vector3 point, Transform target)
        {
            Vector3 d = point - origin;
            float dist = d.magnitude;
            if (dist < 1e-3f) return true;
            int count = Physics.RaycastNonAlloc(origin, d / dist, _rayHits, dist, config.obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider c = _rayHits[i].collider;
                if (c == null || c == _hurtbox) continue;
                Transform t = c.transform;
                if (t.IsChildOf(transform) || (target != null && t.IsChildOf(target))) continue;
                if (c.GetComponentInParent<Fighter>() != null) continue; // other characters do not block swings
                return false;
            }
            return true;
        }

        public bool IsAlly(Fighter other) => other == this || (teamId >= 0 && other.teamId == teamId);

        // ---------------- Facing ----------------

        private Vector3 AimDirection()
        {
            Vector3 aim = _input != null ? _input.AimDirection : Vector3.zero;
            aim.y = 0f;
            return aim.sqrMagnitude > 1e-4f ? aim.normalized : FlatForward();
        }

        private Vector3 FlatForward()
        {
            Vector3 f = transform.forward;
            f.y = 0f;
            return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward;
        }

        /// <summary>Soft lock: snap to the nearest enemy roughly in the aim direction when a swing starts.</summary>
        private void FaceAttackTarget()
        {
            Vector3 aim = AimDirection();
            Fighter best = FindSoftLockTarget(aim, config.softLockArcDegrees);
            Vector3 dir = aim;
            if (best != null)
            {
                dir = best.transform.position - transform.position;
                dir.y = 0f;
            }
            if (dir.sqrMagnitude > 1e-6f) transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
        }

        private Fighter FindSoftLockTarget(Vector3 aim, float arcDegrees)
        {
            Fighter best = null;
            float bestDist = config.softLockRange;
            Vector3 pos = transform.position;
            for (int i = 0; i < s_All.Count; i++)
            {
                Fighter f = s_All[i];
                if (f == null || IsAlly(f) || !f.IsAlive) continue;
                Vector3 to = f.transform.position - pos;
                if (Mathf.Abs(to.y) > config.maxHeightDifference) continue;
                to.y = 0f;
                float d = to.magnitude;
                if (d > bestDist) continue;
                if (d > 1e-3f && Vector3.Angle(aim, to) > arcDegrees * 0.5f) continue;
                best = f;
                bestDist = d;
            }
            return best;
        }

        /// <summary>
        /// While blocking the guard keeps facing the aim direction, or the nearest enemy, or the direction it was raised in.
        /// The guard keeps its own rotation and re-applies it after the motor (which turns toward the move direction),
        /// so moving or backing off while blocking never turns the back to the enemy.
        /// </summary>
        private void HoldGuardFacing(float dt)
        {
            Vector3 aim = _input != null ? _input.AimDirection : Vector3.zero;
            aim.y = 0f;
            if (aim.sqrMagnitude < 1e-4f)
            {
                Fighter nearest = FindSoftLockTarget(FlatForward(), 360f);
                if (nearest != null)
                {
                    aim = nearest.transform.position - transform.position;
                    aim.y = 0f;
                }
            }
            if (aim.sqrMagnitude > 1e-4f)
            {
                Quaternion target = Quaternion.LookRotation(aim.normalized, Vector3.up);
                _guardRotation = Quaternion.RotateTowards(_guardRotation, target, config.blockTurnSpeed * dt);
            }
            transform.rotation = _guardRotation;
        }

        // ---------------- Receiving damage ----------------

        public DamageResult ApplyDamage(DamageInfo info)
        {
            if (!IsAlive) return DamageResult.Ignored;

            var defense = new DefenseState
            {
                Blocking = _guard.IsBlocking,
                ParryWindow = _guard.IsParryWindow,
                FacingAttacker = MeleeHitMath.IsFacing(transform.forward, -info.Direction, config.blockArcDegrees),
                Invulnerable = _motorState != null && _motorState.IsInvulnerable,
                Stamina = Stamina.Current,
            };

            DamageOutcome outcome = DamageCalculator.Resolve(info, defense, config);
            if (outcome.StaminaCost > 0f) Stamina.Spend(outcome.StaminaCost);
            if (outcome.Damage > 0f) Health.ApplyDamage(outcome.Damage, info.Unblockable);

            if (!Health.IsAlive)
            {
                outcome.Result = DamageResult.Killed;
                _combo.Cancel();
                _guard.Cancel();
                _stun = 0f;
                DamageTaken?.Invoke(outcome);
                Died?.Invoke();
                return DamageResult.Killed;
            }

            if (outcome.Result == DamageResult.Blocked)
            {
                // Blockstun: cannot attack for a moment, but the guard stays up.
                _blockStun = Mathf.Max(_blockStun, outcome.DefenderStun);
            }
            else if (outcome.DefenderStun > 0f)
            {
                ApplyStun(outcome.DefenderStun);
            }

            DamageTaken?.Invoke(outcome);
            return outcome.Result;
        }

        /// <summary>Applies unblockable environment damage (e.g. poison zone in M4).</summary>
        public DamageResult ApplyEnvironmentDamage(float amount) => ApplyDamage(DamageInfo.Environment(amount));

        private void OnDrawGizmosSelected()
        {
            if (config == null) return;
            AttackData a = CurrentAttack;
            float range = a != null ? a.range : (unarmed != null && unarmed.ComboLength > 0 ? unarmed.combo[0].range : 1f);
            Gizmos.color = AttackPhase == AttackPhase.Active ? Color.red : Color.yellow;
            Gizmos.DrawWireSphere(AttackOrigin, range);
        }
    }
}
