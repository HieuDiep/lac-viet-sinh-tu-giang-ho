using LacViet.CameraSystem;
using LacViet.Gameplay;
using LacViet.Input;
using UnityEngine;

namespace LacViet.Network
{
    /// <summary>
    /// The local human's controls and camera in a multiplayer scene. Input devices stay on this object (not on the
    /// networked character), feed a <see cref="NetInputCollector"/>, and the owning <see cref="NetworkPlayer"/> sends
    /// one frame per network tick. With <c>-mpBot</c> an autopilot replaces the human (automated two-client tests).
    /// </summary>
    [DefaultExecutionOrder(-90)] // after PlayerInputSource / PlayerActionInput (-100)
    public sealed class LocalInputRig : MonoBehaviour
    {
        public static LocalInputRig Instance { get; private set; }

        [SerializeField] private PlayerInputSource moveInput;
        [SerializeField] private PlayerActionInput actionInput;
        [SerializeField] private ThirdPersonCamera orbitCamera;
        [SerializeField] private NetworkMatchConfig config;

        private readonly NetInputCollector _collector = new NetInputCollector();
        private Transform _target;
        private float _botNextSwing;
        private Vector3 _botProgressPos;
        private float _botProgressCheckAt;
        private float _botDetourUntil;
        private float _botDetourSide = 1f;

        public NetInputCollector Collector => _collector;
        public ThirdPersonCamera Camera => orbitCamera;
        public bool Autopilot { get; set; }
        /// <summary>True while UI (menu) has focus: input is released and not sent.</summary>
        public bool Suspended { get; set; }

        public void Setup(PlayerInputSource move, PlayerActionInput actions, ThirdPersonCamera cam, NetworkMatchConfig matchConfig)
        {
            moveInput = move;
            actionInput = actions;
            orbitCamera = cam;
            config = matchConfig;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Points the camera at the local character (null = no character, e.g. in the menu or after leaving).</summary>
        public void Follow(Transform character)
        {
            _target = character;
            if (orbitCamera == null) return;
            orbitCamera.Setup(orbitCamera.Config, character, moveInput);
            if (character != null) orbitCamera.Snap();
        }

        private void Update()
        {
            if (Suspended || _target == null)
            {
                _collector.ReleaseAll();
                return;
            }

            if (orbitCamera != null) _collector.ViewYaw = orbitCamera.transform.eulerAngles.y;

            if (Autopilot)
            {
                RunAutopilot();
                return;
            }

            if (moveInput != null)
            {
                _collector.Move = moveInput.Move;
                _collector.Sprint = moveInput.SprintHeld;
            }
            if (actionInput != null)
            {
                _collector.Block = actionInput.BlockHeld;
                _collector.JumpHeld = actionInput.JumpHeld;
            }
            _collector.AddPresses(
                moveInput != null && moveInput.JumpPressed,
                moveInput != null && moveInput.DodgePressed,
                actionInput != null && actionInput.AttackPressed,
                actionInput != null && actionInput.HeavyAttackPressed,
                actionInput != null && actionInput.SwitchWeaponPressed);
        }

        /// <summary>Test autopilot: walk to the nearest living opponent and swing when in range.</summary>
        private void RunAutopilot()
        {
            NetworkPlayer enemy = NetworkPlayer.FindNearestOpponent(_target);
            _collector.Sprint = false;
            _collector.Block = false;
            _collector.JumpHeld = false;
            if (enemy == null)
            {
                _collector.Move = Vector2.zero;
                return;
            }

            Vector3 to = enemy.transform.position - _target.position;
            to.y = 0f;
            float dist = to.magnitude;
            // Express the world direction in the camera's frame (the server moves relative to the sent view yaw).
            float yaw = _collector.ViewYaw;
            Vector3 local = Quaternion.Euler(0f, -yaw, 0f) * (dist > 1e-3f ? to / dist : Vector3.zero);
            float range = config != null ? config.botAttackRange : 1.8f;

            if (dist > range)
            {
                // Unstick: when walking at the enemy makes no progress (wall, pillar), side-step for a moment, alternating sides.
                if (Time.time >= _botProgressCheckAt)
                {
                    Vector3 moved = _target.position - _botProgressPos;
                    moved.y = 0f;
                    if (moved.magnitude < 0.3f && Time.time >= _botDetourUntil)
                    {
                        _botDetourUntil = Time.time + 1.5f;
                        _botDetourSide = -_botDetourSide;
                    }
                    _botProgressPos = _target.position;
                    _botProgressCheckAt = Time.time + 1.2f;
                }
                Vector2 toward = new Vector2(local.x, local.z);
                if (Time.time < _botDetourUntil)
                {
                    Vector2 side = new Vector2(toward.y, -toward.x) * _botDetourSide;
                    toward = (side * 0.9f + toward * 0.3f).normalized;
                }
                _collector.Move = toward;
                _collector.Sprint = dist > range * 3f;
            }
            else
            {
                // In range: face the enemy (tiny forward push) and swing on a timer.
                _collector.Move = new Vector2(local.x, local.z) * 0.2f;
                if (Time.time >= _botNextSwing)
                {
                    _collector.AddPresses(false, false, true, false, false);
                    _botNextSwing = Time.time + (config != null ? config.botAttackInterval : 0.9f);
                }
            }
        }
    }
}
