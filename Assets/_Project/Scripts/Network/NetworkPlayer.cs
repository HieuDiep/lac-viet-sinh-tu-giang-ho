using System;
using System.Collections.Generic;
using LacViet.Combat;
using LacViet.Core;
using LacViet.Gameplay;
using LacViet.Player;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;

namespace LacViet.Network
{
    /// <summary>
    /// Networked martial artist (ADR-070). The server owns the simulation: it runs the unchanged M1/M2 components
    /// (CharacterMotor, Fighter, QingGongController, CombatCharacter, animator bridges) fed by
    /// <see cref="NetworkInputSource"/>. Clients only send input and display the result: position/rotation through
    /// NetworkTransform, animation through NetworkAnimator, health/stamina/weapon/score through NetworkVariables.
    /// A client can never set its own position, health or hits.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkPlayer : NetworkBehaviour
    {
        private static readonly List<NetworkPlayer> s_All = new List<NetworkPlayer>(8);
        /// <summary>Every spawned networked player on this peer.</summary>
        public static IReadOnlyList<NetworkPlayer> All => s_All;

        /// <summary>Raised on every peer when a player spawns or despawns (HUD refresh).</summary>
        public static event Action RosterChanged;

        /// <summary>
        /// Server-side combat trace (swings, hits, hit-query details) for test evidence. Null = off (no allocations);
        /// MultiplayerBootstrap sets it when -mpLog is given.
        /// </summary>
        public static Action<string> ServerTrace;

        [SerializeField] private NetworkMatchConfig config;
        [SerializeField] private NetworkInputSource input;
        [SerializeField] private CharacterMotor motor;
        [SerializeField] private Fighter fighter;
        [SerializeField] private QingGongController qingGong;
        [SerializeField] private CombatCharacter combatCharacter;
        [SerializeField] private PlayerAnimatorBridge locomotionBridge;
        [SerializeField] private FighterAnimatorBridge combatBridge;
        [SerializeField] private NetworkTransform networkTransform;
        [SerializeField] private Animator animator;

        private readonly NetworkVariable<float> _health = new NetworkVariable<float>();
        private readonly NetworkVariable<float> _maxHealth = new NetworkVariable<float>(100f);
        private readonly NetworkVariable<byte> _staminaPercent = new NetworkVariable<byte>(100);
        private readonly NetworkVariable<bool> _alive = new NetworkVariable<bool>(true);
        private readonly NetworkVariable<int> _weaponIndex = new NetworkVariable<int>(-1);
        private readonly NetworkVariable<int> _kills = new NetworkVariable<int>();
        private readonly NetworkVariable<int> _deaths = new NetworkVariable<int>();

        private int _loadoutCursor;
        private float _respawnAt = -1f;
        private readonly Vector3[] _occupied = new Vector3[16];

        public float Health => _health.Value;
        public float MaxHealth => _maxHealth.Value;
        public float StaminaFraction => _staminaPercent.Value / 100f;
        public bool IsAliveNet => _alive.Value;
        public int Kills => _kills.Value;
        public int Deaths => _deaths.Value;
        public int WeaponIndex => _weaponIndex.Value;
        public Fighter Fighter => fighter;
        public NetworkInputSource Input => input;
        public string DisplayName => "Hiệp khách " + (OwnerClientId + 1);
        /// <summary>Weapon currently equipped (from the replicated index), or null for bare hands.</summary>
        public WeaponConfig Weapon =>
            config != null && config.loadout != null && _weaponIndex.Value >= 0 && _weaponIndex.Value < config.loadout.Length
                ? config.loadout[_weaponIndex.Value] : null;

        /// <summary>Raised on every peer when this player's health crosses zero (true = died).</summary>
        public event Action<NetworkPlayer, bool> AliveChanged;

        public void Setup(NetworkMatchConfig matchConfig, NetworkInputSource netInput, CharacterMotor characterMotor, Fighter characterFighter,
            QingGongController khinhCong, CombatCharacter link, PlayerAnimatorBridge locomotion, FighterAnimatorBridge combatAnim,
            NetworkTransform netTransform, Animator characterAnimator)
        {
            config = matchConfig;
            input = netInput;
            motor = characterMotor;
            fighter = characterFighter;
            qingGong = khinhCong;
            combatCharacter = link;
            locomotionBridge = locomotion;
            combatBridge = combatAnim;
            networkTransform = netTransform;
            animator = characterAnimator;
        }

        // ------------------------------------------------------------------ lifecycle

        public override void OnNetworkSpawn()
        {
            if (!s_All.Contains(this)) s_All.Add(this);
            gameObject.name = "Player_" + OwnerClientId;

            _weaponIndex.OnValueChanged += OnWeaponIndexChanged;
            _alive.OnValueChanged += OnAliveChanged;

            if (IsServer)
            {
                if (animator != null) animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // headless server has no camera
                fighter.Died += OnServerDied;
                fighter.HitLanded += OnServerHitLanded;
                fighter.AttackStarted += OnServerAttackStarted;
                fighter.AttackActiveBegan += OnServerAttackActive;
                input.Clear();
                EquipLoadoutSlot(0);
                PushState();
            }
            else
            {
                // Pure view: the server decides everything this character does.
                SetSimulationEnabled(false);
            }

            ApplyWeaponVisual(_weaponIndex.Value);

            if (IsOwner && IsLocalPlayer)
            {
                if (LocalInputRig.Instance != null) LocalInputRig.Instance.Follow(transform);
                NetworkManager.NetworkTickSystem.Tick += OnOwnerTick;
            }

            RosterChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            s_All.Remove(this);
            _weaponIndex.OnValueChanged -= OnWeaponIndexChanged;
            _alive.OnValueChanged -= OnAliveChanged;
            if (fighter != null)
            {
                fighter.Died -= OnServerDied;
                fighter.HitLanded -= OnServerHitLanded;
                fighter.AttackStarted -= OnServerAttackStarted;
                fighter.AttackActiveBegan -= OnServerAttackActive;
            }
            if (IsOwner && IsLocalPlayer)
            {
                if (NetworkManager != null && NetworkManager.NetworkTickSystem != null) NetworkManager.NetworkTickSystem.Tick -= OnOwnerTick;
                if (LocalInputRig.Instance != null) LocalInputRig.Instance.Follow(null);
            }
            RosterChanged?.Invoke();
        }

        public override void OnDestroy()
        {
            s_All.Remove(this);
            base.OnDestroy();
        }

        private void SetSimulationEnabled(bool on)
        {
            if (motor != null) motor.enabled = on;
            if (fighter != null) fighter.enabled = on;
            if (qingGong != null) qingGong.enabled = on;
            if (combatCharacter != null) combatCharacter.enabled = on;
            if (locomotionBridge != null) locomotionBridge.enabled = on;
            if (combatBridge != null) combatBridge.enabled = on;
            if (input != null) input.enabled = on;
            var cc = GetComponent<CharacterController>();
            if (cc != null) cc.enabled = on;
        }

        // ------------------------------------------------------------------ input (owner → server)

        private void OnOwnerTick()
        {
            LocalInputRig rig = LocalInputRig.Instance;
            if (rig == null) return;
            SubmitInputRpc(rig.Collector.NextFrame());

            // Round-trip probe once a second: the transport's own RTT only refreshes on
            // reliable acks, which this unreliable input stream rarely produces.
            if (!IsServer && Time.realtimeSinceStartupAsDouble >= _nextPingAt)
            {
                _nextPingAt = Time.realtimeSinceStartupAsDouble + 1.0;
                PingRpc(Time.realtimeSinceStartupAsDouble);
            }
        }

        private double _nextPingAt;

        /// <summary>Latest measured round trip to the server in ms (owner client only; -1 = not yet measured).</summary>
        public float MeasuredRttMs { get; private set; } = -1f;

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        private void PingRpc(double sentAt, RpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            PongRpc(sentAt);
        }

        [Rpc(SendTo.Owner, Delivery = RpcDelivery.Unreliable)]
        private void PongRpc(double sentAt)
        {
            float sample = (float)((Time.realtimeSinceStartupAsDouble - sentAt) * 1000.0);
            if (sample < 0f) return;
            MeasuredRttMs = MeasuredRttMs < 0f ? sample : Mathf.Lerp(MeasuredRttMs, sample, 0.5f);
        }

        [Rpc(SendTo.Server, Delivery = RpcDelivery.Unreliable)]
        private void SubmitInputRpc(NetInputFrame frame, RpcParams rpcParams = default)
        {
            // Only the owning client may steer this character.
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            input.Submit(frame);
        }

        // ------------------------------------------------------------------ server simulation

        private void Update()
        {
            if (!IsSpawned || !IsServer) return;

            if (fighter.IsAlive && input.SwitchWeaponPressed && !fighter.IsAttacking && !fighter.IsStunned)
                EquipLoadoutSlot(_loadoutCursor + 1);

            if (!fighter.IsAlive && _respawnAt >= 0f && Time.time >= _respawnAt) ServerRespawn();

            PushState();
        }

        private void PushState()
        {
            if (fighter.Health == null) return;
            float hp = Mathf.Ceil(fighter.Health.Current);
            if (!Mathf.Approximately(_health.Value, hp)) _health.Value = hp;
            if (!Mathf.Approximately(_maxHealth.Value, fighter.Health.Max)) _maxHealth.Value = fighter.Health.Max;
            byte st = (byte)Mathf.Clamp(Mathf.RoundToInt(fighter.Stamina.Fraction * 100f), 0, 100);
            if (_staminaPercent.Value != st) _staminaPercent.Value = st;
            if (_alive.Value != fighter.IsAlive) _alive.Value = fighter.IsAlive;
        }

        private void EquipLoadoutSlot(int slot)
        {
            int count = config != null && config.loadout != null ? config.loadout.Length : 0;
            if (count == 0)
            {
                fighter.SetWeapon(null);
                _weaponIndex.Value = -1;
                return;
            }
            _loadoutCursor = ((slot % count) + count) % count;
            fighter.SetWeapon(config.loadout[_loadoutCursor]);
            _weaponIndex.Value = _loadoutCursor;
        }

        private void OnServerDied()
        {
            _deaths.Value++;
            _respawnAt = Time.time + (config != null ? config.respawnSeconds : 5f);
            input.Clear();
            PushState();
        }

        private void OnServerHitLanded(IDamageable target, DamageResult result)
        {
            var victim = (target as Component) != null ? ((Component)target).GetComponent<NetworkPlayer>() : null;
            ServerTrace?.Invoke($"HIT P{OwnerClientId} -> {(victim != null ? "P" + victim.OwnerClientId : target.ToString())} {result}");
            if (result != DamageResult.Killed) return;
            if (victim != null && victim != this) _kills.Value++;
        }

        private void OnServerAttackStarted(AttackData attack, int comboIndex, bool heavy)
        {
            ServerTrace?.Invoke($"SWING P{OwnerClientId} combo={comboIndex} heavy={heavy} stamina={fighter.Stamina.Current:F0}");
        }

        private void OnServerAttackActive()
        {
            if (ServerTrace != null) ServerTrace("ACTIVE P" + OwnerClientId + " " + fighter.DescribeHitQuery(fighter.CurrentAttack));
        }

        /// <summary>Server: revive at the spawn point farthest from living players.</summary>
        public void ServerRespawn()
        {
            if (!IsServer) return;
            int n = 0;
            for (int i = 0; i < s_All.Count && n < _occupied.Length; i++)
            {
                NetworkPlayer p = s_All[i];
                if (p == null || p == this || !p.IsAliveNet) continue;
                _occupied[n++] = p.transform.position;
            }
            Vector3[] spawns = config != null ? config.spawnPoints : null;
            int index = MatchRules.PickSpawn(spawns, _occupied, n, (int)OwnerClientId);
            Vector3 pos = index >= 0 ? spawns[index] : transform.position;
            Quaternion rot = FacingArenaCentre(pos);

            fighter.Revive();
            motor.Teleport(pos, rot.eulerAngles.y);
            if (networkTransform != null) networkTransform.Teleport(pos, rot, transform.localScale);
            if (qingGong != null) qingGong.ResetState();
            input.Clear();
            _respawnAt = -1f;
            PushState();
        }

        /// <summary>Rotation looking from <paramref name="pos"/> toward the world origin (arena centre).</summary>
        public static Quaternion FacingArenaCentre(Vector3 pos)
        {
            Vector3 d = -pos;
            d.y = 0f;
            return d.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(d.normalized, Vector3.up) : Quaternion.identity;
        }

        // ------------------------------------------------------------------ replicated presentation

        private void OnWeaponIndexChanged(int previous, int current) => ApplyWeaponVisual(current);

        private void ApplyWeaponVisual(int index)
        {
            if (IsServer || fighter == null) return; // the server already equipped it
            WeaponConfig w = config != null && config.loadout != null && index >= 0 && index < config.loadout.Length ? config.loadout[index] : null;
            fighter.SetWeapon(w); // fires WeaponChanged → HeldWeaponVisual shows the model in hand
        }

        private void OnAliveChanged(bool previous, bool current) => AliveChanged?.Invoke(this, current);

        // ------------------------------------------------------------------ queries

        /// <summary>The local client's own player, or null.</summary>
        public static NetworkPlayer Local
        {
            get
            {
                for (int i = 0; i < s_All.Count; i++)
                    if (s_All[i] != null && s_All[i].IsLocalPlayer) return s_All[i];
                return null;
            }
        }

        /// <summary>Nearest other living player to <paramref name="from"/> (test autopilot).</summary>
        public static NetworkPlayer FindNearestOpponent(Transform from)
        {
            if (from == null) return null;
            NetworkPlayer best = null;
            float bestSqr = float.MaxValue;
            for (int i = 0; i < s_All.Count; i++)
            {
                NetworkPlayer p = s_All[i];
                if (p == null || p.transform == from || !p.IsAliveNet) continue;
                float d = (p.transform.position - from.position).sqrMagnitude;
                if (d < bestSqr) { bestSqr = d; best = p; }
            }
            return best;
        }
    }
}
