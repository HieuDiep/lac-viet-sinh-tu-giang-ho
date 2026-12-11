using LacViet.Combat;
using LacViet.Core;
using LacViet.Input;
using LacViet.Weapons;
using UnityEngine;

namespace LacViet.AI
{
    /// <summary>
    /// Drives a character exactly like a player would: it implements the same movement (IInputSource) and
    /// combat (IActionInputSource) interfaces, so bots obey the same rules, cooldowns and stamina.
    /// Movement is world-space (the bot's CharacterMotor must have no view transform).
    /// M2 steering is direct with obstacle look-ahead; NavMesh paths come with the M3 map (T-028).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class BotController : MonoBehaviour, IInputSource, IActionInputSource
    {
        private static readonly float[] AvoidAngles = { 35f, 70f, 110f };

        [SerializeField] private BotConfig config;
        [SerializeField] private Fighter fighter;
        [SerializeField] private WeaponHolder weaponHolder;
        [Tooltip("Added to the config seed so bots do not act in sync.")]
        [SerializeField] private int botIndex;
        [SerializeField] private bool autoTick = true;

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private BotBrain _brain;
        private Fighter _target;
        private WeaponPickup _pickup;
        private float _perceptionTimer;
        private Vector3 _lastPosition;
        private float _avoidSign = 1f;
        private Vector3 _avoidDir;
        private float _avoidCommitLeft;
        private float _sinceBlocked = float.PositiveInfinity;

        // IInputSource
        public Vector2 Move { get; private set; }
        public Vector2 Look => Vector2.zero;
        public bool SprintHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool DodgePressed { get; private set; }

        // IActionInputSource
        public bool AttackPressed { get; private set; }
        public bool HeavyAttackPressed { get; private set; }
        public bool BlockHeld { get; private set; }
        public bool InteractPressed { get; private set; }
        public bool SwitchWeaponPressed => false;
        public bool JumpHeld => false;
        public Vector3 AimDirection { get; private set; }

        public BotConfig Config => config;
        public BotBrain Brain => _brain;
        public BotState State => _brain != null ? _brain.State : BotState.Wander;
        public Fighter Target => _target;
        public Fighter Fighter => fighter;
        public bool AutoTick { get => autoTick; set => autoTick = value; }

        public void Setup(BotConfig botConfig, Fighter self, WeaponHolder holder, int index)
        {
            config = botConfig;
            fighter = self;
            weaponHolder = holder;
            botIndex = index;
            Initialize();
        }

        private void Awake()
        {
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (weaponHolder == null) weaponHolder = GetComponent<WeaponHolder>();
            if (config != null && _brain == null) Initialize();
        }

        private void Initialize()
        {
            _brain = new BotBrain(config, config.seed + botIndex * 7919, transform.position);
            _lastPosition = transform.position;
            _perceptionTimer = 0f;
            _avoidSign = (botIndex & 1) == 0 ? 1f : -1f;
        }

        /// <summary>Restarts decision making from the current position (after respawn).</summary>
        public void ResetBrain()
        {
            _target = null;
            _pickup = null;
            if (config != null) Initialize();
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            ClearOneFrameButtons();
            if (_brain == null || fighter == null || dt <= 0f) return;

            Vector3 pos = transform.position;
            Vector3 delta = pos - _lastPosition;
            delta.y = 0f;
            float speed = delta.magnitude / dt;
            _lastPosition = pos;

            if (!fighter.IsAlive)
            {
                Move = Vector2.zero;
                SprintHeld = false;
                BlockHeld = false;
                _brain.Tick(dt, new BotPerception { IsAlive = false });
                return;
            }

            _perceptionTimer -= dt;
            if (_perceptionTimer <= 0f)
            {
                _perceptionTimer = config.perceptionInterval;
                ScanForTarget(pos);
                _pickup = fighter.HasWeapon ? null : WeaponPickup.FindNearest(pos, config.pickupSearchRadius);
            }
            if (_target != null && (!_target.IsAlive || !_target.isActiveAndEnabled
                                    || (_target.transform.position - pos).sqrMagnitude > config.loseTargetRange * config.loseTargetRange))
                _target = null;
            if (_pickup != null && !_pickup.IsAvailable) _pickup = null;

            WeaponConfig weapon = fighter.Weapon;
            var p = new BotPerception
            {
                IsAlive = true,
                Position = pos,
                Speed = speed,
                HealthFraction = fighter.Health.Fraction,
                IsBusy = fighter.IsAttacking || fighter.IsStunned,
                HasWeapon = fighter.HasWeapon,
                OpeningRange = weapon != null ? weapon.OpeningRange : 1f,
                HasTarget = _target != null,
                HasPickup = _pickup != null,
                PickupReach = fighter.Config.pickupRadius,
            };
            if (_target != null)
            {
                p.TargetPosition = _target.transform.position;
                p.TargetWindingUp = _target.AttackPhase == AttackPhase.Windup;
                p.TargetAttackCommitted = _target.IsCommitted;
                p.TargetBlocking = _target.IsBlocking;
            }
            if (_pickup != null) p.PickupPosition = _pickup.transform.position;

            BotIntent it = _brain.Tick(dt, p);

            Vector3 move = Steer(it.Move, dt);
            Move = new Vector2(move.x, move.z);
            SprintHeld = it.Sprint;
            JumpPressed = it.Jump;
            DodgePressed = it.Dodge;
            AttackPressed = it.Attack;
            HeavyAttackPressed = it.Heavy;
            BlockHeld = it.Block;
            InteractPressed = it.Interact;
            AimDirection = it.Aim;
        }

        private void ClearOneFrameButtons()
        {
            JumpPressed = false;
            DodgePressed = false;
            AttackPressed = false;
            HeavyAttackPressed = false;
            InteractPressed = false;
        }

        // ---------------- Perception ----------------

        private void ScanForTarget(Vector3 pos)
        {
            Fighter best = null;
            float bestDist = config.detectionRange;
            var all = Fighter.All;
            for (int i = 0; i < all.Count; i++)
            {
                Fighter f = all[i];
                if (f == null || f == fighter || !f.IsAlive || fighter.IsAlly(f)) continue;
                float d = Vector3.Distance(pos, f.transform.position);
                if (d > bestDist) continue;
                if (!CanSee(f)) continue;
                best = f;
                bestDist = d;
            }

            if (best == null) return; // keep the remembered target until it is lost (checked every tick)
            if (_target == null || _target == best) { _target = best; return; }
            // Switch only to a clearly closer enemy.
            float current = Vector3.Distance(pos, _target.transform.position);
            if (bestDist < current * 0.5f) _target = best;
        }

        private bool CanSee(Fighter other)
        {
            Vector3 from = fighter.Center;
            Vector3 to = other.Center;
            Vector3 d = to - from;
            float dist = d.magnitude;
            if (dist < 1e-3f) return true;
            int n = Physics.RaycastNonAlloc(from, d / dist, _hits, dist, fighter.Config.obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform) || c.transform.IsChildOf(other.transform)) continue;
                if (c.GetComponent<Fighter>() != null) continue;
                return false;
            }
            return true;
        }

        /// <summary>Debug text: what the bot can perceive right now (used in test failure messages and the inspector).</summary>
        public string DescribePerception()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"state={State} target={(_target != null ? _target.name : "null")} fighters={Fighter.All.Count} pos={transform.position}");
            var all = Fighter.All;
            for (int i = 0; i < all.Count; i++)
            {
                Fighter f = all[i];
                if (f == null) { sb.Append(" | <destroyed>"); continue; }
                sb.Append($" | {f.name}: d={Vector3.Distance(transform.position, f.transform.position):F1} self={f == fighter} ally={fighter.IsAlly(f)} alive={f.IsAlive} see={(f == fighter ? "-" : CanSee(f).ToString())} center={f.Center}");
            }
            return sb.ToString();
        }

        // ---------------- Steering ----------------

        /// <summary>
        /// Obstacle avoidance. When the direct way is blocked the bot follows the wall's tangent and commits to that side
        /// for a short time, so it walks around a wall instead of oscillating in front of it (found in Unity PlayMode).
        /// </summary>
        private Vector3 Steer(Vector3 desired, float dt)
        {
            desired.y = 0f;
            float mag = desired.magnitude;
            if (mag < 1e-3f) return Vector3.zero;
            Vector3 dir = desired / mag;

            Vector3 normal;
            bool directBlocked = Probe(dir, out normal);
            bool newEpisode = _sinceBlocked > config.avoidCommitTime; // first contact with this obstacle
            _sinceBlocked = directBlocked ? 0f : _sinceBlocked + dt;
            if (_avoidCommitLeft > 0f)
            {
                _avoidCommitLeft -= dt;
                if (!directBlocked) _avoidCommitLeft = 0f;
                else if (!Probe(_avoidDir, out _)) return _avoidDir * mag;
            }
            if (!directBlocked) return desired;

            // Wall following: move along the surface we hit, on the side we already chose if possible.
            normal.y = 0f;
            if (normal.sqrMagnitude > 1e-4f)
            {
                Vector3 tangent = Vector3.Cross(Vector3.up, normal.normalized);
                float side = Vector3.Dot(tangent, dir);
                // Choose the side once per obstacle; re-deciding every frame made the bot swing back and forth
                // in front of a wall as the angle to the target changed (Unity PlayMode TC-M2-17).
                float sign = newEpisode && Mathf.Abs(side) > 0.2f ? Mathf.Sign(side) : _avoidSign;
                for (int s = 0; s < 2; s++)
                {
                    Vector3 t = tangent * (s == 0 ? sign : -sign);
                    if (Probe(t, out _)) continue;
                    _avoidSign = s == 0 ? sign : -sign;
                    _avoidDir = t;
                    _avoidCommitLeft = config.avoidCommitTime;
                    return t * mag;
                }
            }

            for (int i = 0; i < AvoidAngles.Length; i++)
            {
                for (int s = 0; s < 2; s++)
                {
                    float sign = s == 0 ? _avoidSign : -_avoidSign;
                    Vector3 alt = Quaternion.Euler(0f, AvoidAngles[i] * sign, 0f) * dir;
                    if (Probe(alt, out _)) continue;
                    _avoidSign = sign;
                    _avoidDir = alt;
                    _avoidCommitLeft = config.avoidCommitTime;
                    return alt * mag;
                }
            }
            return desired; // fully blocked: BotBrain's stuck detection takes over
        }

        /// <summary>True when an obstacle is within the look-ahead in <paramref name="dir"/>; returns its surface normal.</summary>
        private bool Probe(Vector3 dir, out Vector3 normal)
        {
            normal = Vector3.zero;
            Vector3 origin = transform.position + Vector3.up * config.avoidProbeHeight;
            int n = Physics.SphereCastNonAlloc(origin, config.avoidProbeRadius, dir, _hits, config.avoidDistance,
                fighter.Config.obstacleMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = _hits[i].collider;
                if (c == null || c.transform.IsChildOf(transform)) continue;
                if (c.GetComponent<Fighter>() != null) continue; // fighters move; do not route around them
                if (_hits[i].distance <= 0f) continue;            // started inside (e.g. ground contact)
                normal = _hits[i].normal;
                return true;
            }
            return false;
        }
    }
}
