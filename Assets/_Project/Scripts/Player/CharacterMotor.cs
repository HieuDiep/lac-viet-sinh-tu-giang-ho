using System;
using LacViet.Input;
using UnityEngine;

namespace LacViet.Player
{
    /// <summary>
    /// Third-person movement on top of Unity's CharacterController: walk/sprint, jump with coyote time and
    /// buffering, dodge with cooldown and invulnerability window. CharacterController.Move is a swept capsule
    /// move, so fast dodges cannot tunnel through walls.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class CharacterMotor : MonoBehaviour, ICharacterMotor
    {
        [SerializeField] private MovementConfig config;
        [Tooltip("Component implementing IInputSource (e.g. PlayerInputSource or a bot brain).")]
        [SerializeField] private MonoBehaviour inputSourceBehaviour;
        [Tooltip("Movement is relative to this transform's yaw (usually the gameplay camera). World-relative if empty.")]
        [SerializeField] private Transform viewTransform;
        [Tooltip("Disable in tests to step the motor manually with Tick().")]
        [SerializeField] private bool autoTick = true;

        private CharacterController _controller;
        private IInputSource _input;
        private JumpTimer _jump;
        private DodgeState _dodge;
        private Vector3 _horizontalVelocity;
        private float _verticalSpeed;
        private bool _grounded;

        public event Action Jumped;
        public event Action Dodged;
        public event Action Landed;

        public MovementConfig Config => config;
        public bool IsGrounded => _grounded;
        public bool IsDodging => _dodge != null && _dodge.IsActive;
        public bool IsInvulnerable => _dodge != null && _dodge.IsInvulnerable;
        public float DodgeCooldownRemaining => _dodge != null ? _dodge.CooldownRemaining : 0f;
        public Vector3 Velocity { get; private set; }
        public bool AutoTick { get => autoTick; set => autoTick = value; }

        // ---- Khinh công hooks (T-024). Kept minimal so combat code never needs the motor's internals. ----

        /// <summary>Current vertical speed in m/s (positive = up).</summary>
        public float VerticalSpeed => _verticalSpeed;

        /// <summary>Fall speed limit while gliding, m/s. 0 = use <see cref="MovementConfig.maxFallSpeed"/>.</summary>
        public float FallSpeedCap { get; set; }

        /// <summary>Starts an upward launch (air jump) with the given vertical speed.</summary>
        public void LaunchVertical(float speed)
        {
            _verticalSpeed = speed;
            _grounded = false;
            _jump?.Reset();
        }

        public void Setup(MovementConfig movementConfig, IInputSource input, Transform view)
        {
            config = movementConfig;
            _input = input;
            inputSourceBehaviour = input as MonoBehaviour;
            viewTransform = view;
            Initialize();
        }

        public void SetInputSource(IInputSource input) => _input = input;
        public void SetViewTransform(Transform view) => viewTransform = view;

        private void Awake()
        {
            if (_input == null && inputSourceBehaviour != null) _input = inputSourceBehaviour as IInputSource;
            if (config != null) Initialize();
        }

        private void Initialize()
        {
            _controller = GetComponent<CharacterController>();
            ApplyShape();
            _jump = new JumpTimer(config.coyoteTime, config.jumpBufferTime);
            _dodge = new DodgeState(config.dodgeDistance, config.dodgeDuration, config.dodgeCooldown,
                config.dodgeInvulnerableStart, config.dodgeInvulnerableEnd);
        }

        private void ApplyShape()
        {
            _controller.height = config.height;
            _controller.radius = config.radius;
            _controller.center = new Vector3(0f, config.height * 0.5f, 0f);
            _controller.slopeLimit = config.slopeLimit;
            _controller.stepOffset = config.stepOffset;
            _controller.skinWidth = config.skinWidth;
            _controller.minMoveDistance = 0f;
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        /// <summary>Moves the character teleport-style (no collision), clearing velocity.</summary>
        public void Teleport(Vector3 position, float yawDegrees)
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yawDegrees, 0f));
            _controller.enabled = true;
            Physics.SyncTransforms();
            _horizontalVelocity = Vector3.zero;
            _verticalSpeed = 0f;
            Velocity = Vector3.zero;
            _grounded = false;
            _jump?.Reset();
            _dodge?.Cancel();
        }

        /// <summary>One simulation step. Called from Update, or manually by tests/server code.</summary>
        public void Tick(float dt)
        {
            if (config == null || _controller == null || !_controller.enabled || dt <= 0f) return;

            Vector2 moveInput = _input != null ? _input.Move : Vector2.zero;
            bool sprint = _input != null && _input.SprintHeld;
            bool jumpPressed = _input != null && _input.JumpPressed;
            bool dodgePressed = _input != null && _input.DodgePressed;

            float viewYaw = viewTransform != null ? viewTransform.eulerAngles.y : 0f;
            Vector3 wishDir = MovementMath.ViewRelativeDirection(moveInput, viewYaw);

            // Dodge start
            if (dodgePressed && (_grounded || config.canDodgeInAir))
            {
                Vector3 dir = wishDir.sqrMagnitude > 0.01f ? wishDir : transform.forward;
                if (_dodge.TryStart(dir))
                {
                    _horizontalVelocity = _dodge.Direction * _dodge.Speed;
                    Dodged?.Invoke();
                }
            }

            Vector3 dodgeStep = _dodge.Tick(dt);
            Vector3 displacement;

            if (_dodge.IsActive || dodgeStep != Vector3.zero)
            {
                displacement = dodgeStep;
                if (!_dodge.IsActive)
                {
                    // Dash finished this step: keep running if the player is still steering, otherwise stop.
                    float exitSpeed = sprint ? config.sprintSpeed : config.walkSpeed;
                    _horizontalVelocity = wishDir.sqrMagnitude > 0.01f
                        ? _dodge.Direction * Mathf.Min(_dodge.Speed, exitSpeed)
                        : Vector3.zero;
                }
            }
            else
            {
                float targetSpeed = sprint ? config.sprintSpeed : config.walkSpeed;
                Vector3 target = wishDir * targetSpeed;
                float accel = wishDir.sqrMagnitude > 0.0001f ? config.groundAcceleration : config.groundDeceleration;
                if (!_grounded) accel *= config.airControl;
                _horizontalVelocity = MovementMath.StepHorizontalVelocity(_horizontalVelocity, target, accel, dt);
                displacement = _horizontalVelocity * dt;
            }

            // Jump (not while dashing)
            bool jumpNow = _jump.Tick(dt, _grounded, jumpPressed && !_dodge.IsActive);
            if (jumpNow && !_dodge.IsActive)
            {
                _verticalSpeed = config.JumpVelocity;
                _grounded = false;
                Jumped?.Invoke();
            }
            else if (_grounded && _verticalSpeed <= 0f)
            {
                _verticalSpeed = -config.groundStickSpeed;
            }
            else
            {
                float maxFall = FallSpeedCap > 0f ? Mathf.Min(FallSpeedCap, config.maxFallSpeed) : config.maxFallSpeed;
                _verticalSpeed = MovementMath.ApplyGravity(_verticalSpeed, config.gravity, maxFall, dt);
            }

            displacement.y = _verticalSpeed * dt;

            Vector3 before = transform.position;
            CollisionFlags flags = _controller.Move(displacement);
            bool wasGrounded = _grounded;
            _grounded = _controller.isGrounded;

            if ((flags & CollisionFlags.Above) != 0 && _verticalSpeed > 0f) _verticalSpeed = 0f;
            if (_grounded && _verticalSpeed < -config.groundStickSpeed) _verticalSpeed = -config.groundStickSpeed;
            if (!wasGrounded && _grounded) Landed?.Invoke();

            // Hitting a wall kills the horizontal speed into it, so we don't keep "pushing" after release.
            if ((flags & CollisionFlags.Sides) != 0)
            {
                Vector3 actual = (transform.position - before) / dt;
                actual.y = 0f;
                if (actual.sqrMagnitude < _horizontalVelocity.sqrMagnitude) _horizontalVelocity = actual;
            }

            Velocity = (transform.position - before) / dt;

            UpdateFacing(_dodge.IsActive ? _dodge.Direction : wishDir, dt);
        }

        private void UpdateFacing(Vector3 dir, float dt)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            Quaternion target = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, config.turnSpeedDegrees * dt);
        }

        private void OnValidate()
        {
            if (config == null) return;
            var cc = GetComponent<CharacterController>();
            if (cc == null) return;
            _controller = cc;
            ApplyShape();
        }
    }
}
