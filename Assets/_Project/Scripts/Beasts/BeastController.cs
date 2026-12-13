using System;
using LacViet.Combat;
using LacViet.Core;
using LacViet.Input;
using LacViet.Player;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Beasts
{
    /// <summary>
    /// Drives a beast through the same movement/combat interfaces as players and bots (so it obeys the same rules),
    /// using <see cref="BeastBrain"/> for decisions. Respawns at its den after <see cref="BeastConfig.respawnSeconds"/>.
    /// Movement is world-space (the motor must have no view transform).
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public sealed class BeastController : MonoBehaviour, IInputSource, IActionInputSource, ILootSource
    {
        /// <summary>Team shared by every beast so they do not fight each other.</summary>
        public const int BeastTeam = 100;

        [SerializeField] private BeastConfig config;
        [SerializeField] private Fighter fighter;
        [SerializeField] private CharacterMotor motor;
        [SerializeField] private int seed;
        [SerializeField] private bool autoTick = true;
        [Tooltip("Off in arenas where a dead beast should stay dead.")]
        [SerializeField] private bool respawn = true;

        private BeastBrain _brain;
        private Fighter _target;
        private Vector3 _home;
        private Vector3 _lastPos;
        private float _scanTimer;
        private bool _wasHit;
        private float _deadTime = -1f;

        public event Action<BeastController> Respawned;

        // IInputSource
        public Vector2 Move { get; private set; }
        public Vector2 Look => Vector2.zero;
        public bool SprintHeld { get; private set; }
        public bool JumpPressed => false;
        public bool DodgePressed => false;
        // IActionInputSource
        public bool AttackPressed { get; private set; }
        public bool HeavyAttackPressed { get; private set; }
        public bool BlockHeld => false;
        public bool InteractPressed => false;
        public bool SwitchWeaponPressed => false;
        public bool JumpHeld => false;
        public Vector3 AimDirection { get; private set; }
        // ILootSource
        public LootTable Loot => config != null ? config.loot : null;
        public int XpReward => config != null ? config.xpReward : 0;
        public bool IsBeast => true;
        public string DisplayName => config != null ? config.displayName : name;

        public BeastConfig Config => config;
        public BeastBrain Brain => _brain;
        public BeastState State => _brain != null ? _brain.State : BeastState.Roam;
        public Fighter Fighter => fighter;
        public Fighter Target => _target;
        public Vector3 Home => _home;
        public bool AutoTick { get => autoTick; set => autoTick = value; }
        public bool Respawn { get => respawn; set => respawn = value; }

        public void Setup(BeastConfig beastConfig, Fighter self, CharacterMotor characterMotor, int seedOffset)
        {
            config = beastConfig;
            fighter = self;
            motor = characterMotor;
            seed = seedOffset;
            Initialize();
        }

        private void Awake()
        {
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (motor == null) motor = GetComponent<CharacterMotor>();
            if (config != null && _brain == null) Initialize();
        }

        private void Initialize()
        {
            _brain = new BeastBrain(config, 7331 + seed * 104729);
            _home = transform.position;
            _lastPos = _home;
            if (fighter != null)
            {
                fighter.TeamId = BeastTeam;
                fighter.DamageTaken -= OnDamaged;
                fighter.DamageTaken += OnDamaged;
            }
        }

        private void OnDestroy()
        {
            if (fighter != null) fighter.DamageTaken -= OnDamaged;
        }

        private void OnDamaged(DamageOutcome outcome)
        {
            if (outcome.Damage > 0f || outcome.Result == DamageResult.Blocked) _wasHit = true;
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            AttackPressed = false;
            HeavyAttackPressed = false;
            if (_brain == null || fighter == null || dt <= 0f) return;

            Vector3 pos = transform.position;
            Vector3 delta = pos - _lastPos;
            delta.y = 0f;
            _lastPos = pos;

            if (!fighter.IsAlive)
            {
                Move = Vector2.zero;
                SprintHeld = false;
                _target = null;
                _brain.Tick(dt, new BeastPerception { IsAlive = false });
                if (_deadTime < 0f) _deadTime = 0f;
                _deadTime += dt;
                if (respawn && _deadTime >= config.respawnSeconds) DoRespawn();
                return;
            }
            _deadTime = -1f;

            _scanTimer -= dt;
            if (_scanTimer <= 0f || (_wasHit && _target == null))
            {
                _scanTimer = config.perceptionInterval;
                Scan(pos, _wasHit ? config.loseRange : config.aggroRange);
            }
            if (_target != null && (!_target.IsAlive || !_target.isActiveAndEnabled
                                    || (_target.transform.position - pos).sqrMagnitude > config.loseRange * config.loseRange))
                _target = null;

            var p = new BeastPerception
            {
                IsAlive = true,
                Position = pos,
                Home = _home,
                Speed = delta.magnitude / dt,
                HealthFraction = fighter.Health.Fraction,
                IsBusy = fighter.IsAttacking || fighter.IsStunned,
                WasHit = _wasHit,
                HasTarget = _target != null,
                TargetPosition = _target != null ? _target.transform.position : pos,
                AttackReach = fighter.Weapon != null ? fighter.Weapon.OpeningRange : 1f,
            };
            _wasHit = false;

            BeastIntent it = _brain.Tick(dt, p);
            Move = new Vector2(it.Move.x, it.Move.z);
            SprintHeld = it.Sprint;
            AttackPressed = it.Attack;
            HeavyAttackPressed = it.Heavy;
            AimDirection = it.Aim;
        }

        private void Scan(Vector3 pos, float range)
        {
            Fighter best = null;
            float bestDist = range;
            var all = Fighter.All;
            for (int i = 0; i < all.Count; i++)
            {
                Fighter f = all[i];
                if (f == null || f == fighter || !f.IsAlive || fighter.IsAlly(f)) continue;
                float d = Vector3.Distance(pos, f.transform.position);
                if (d > bestDist) continue;
                best = f;
                bestDist = d;
            }
            if (best != null && (_target == null || bestDist < Vector3.Distance(pos, _target.transform.position) * 0.5f))
                _target = best;
        }

        /// <summary>Brings the beast back to full health at its den.</summary>
        public void DoRespawn()
        {
            fighter.Revive();
            if (motor != null) motor.Teleport(_home, UnityEngine.Random.Range(0f, 360f));
            else transform.position = _home;
            _lastPos = _home;
            _target = null;
            _brain.Reset();
            _deadTime = -1f;
            Respawned?.Invoke(this);
        }
    }
}
