using System;
using LacViet.Core;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>
    /// Khinh công on top of a character motor: air jump (press jump in the air) and glide (hold jump while falling).
    /// Runs before the motor so the launch/fall cap apply in the same frame.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class QingGongController : MonoBehaviour
    {
        [SerializeField] private QingGongConfig config;
        [Tooltip("Component implementing IActionInputSource.")]
        [SerializeField] private MonoBehaviour actionInputBehaviour;
        [SerializeField] private bool autoTick = true;

        private IActionInputSource _input;
        private IAerialMotor _motor;
        private QingGongState _state;
        private bool _prevJumpHeld;
        private bool _wasGliding;

        public event Action AirJumped;
        /// <summary>true = glide started, false = glide ended.</summary>
        public event Action<bool> GlideChanged;

        public QingGongConfig Config => config;
        public ResourcePool InnerPower => _state != null ? _state.Power : null;
        public bool IsGliding => _state != null && _state.IsGliding;
        public int AirJumpsUsed => _state != null ? _state.AirJumpsUsed : 0;
        public bool AutoTick { get => autoTick; set => autoTick = value; }
        /// <summary>Set by the owner while khinh công is not allowed (stunned, attacking, dead).</summary>
        public bool Blocked { get; set; }

        public void Setup(QingGongConfig qingGongConfig, IActionInputSource input, IAerialMotor motor)
        {
            config = qingGongConfig;
            _input = input;
            actionInputBehaviour = input as MonoBehaviour;
            _motor = motor;
            _state = new QingGongState(config);
        }

        public void SetMotor(IAerialMotor motor) => _motor = motor;
        public void SetActionInput(IActionInputSource input) => _input = input;

        private void Awake()
        {
            if (_input == null && actionInputBehaviour != null) _input = actionInputBehaviour as IActionInputSource;
            if (_state == null && config != null) _state = new QingGongState(config);
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        public void Tick(float dt)
        {
            if (_state == null || _motor == null || dt <= 0f) return;

            bool held = !Blocked && _input != null && _input.JumpHeld;
            bool pressed = held && !_prevJumpHeld;
            _prevJumpHeld = held;

            QingGongOutput o = _state.Tick(dt, _motor.IsGrounded, pressed, held, _motor.VerticalSpeed);
            if (o.LaunchSpeed > 0f)
            {
                _motor.LaunchVertical(o.LaunchSpeed);
                AirJumped?.Invoke();
            }

            _motor.FallSpeedCap = o.Gliding ? config.glideFallSpeed : 0f;
            if (o.Gliding != _wasGliding)
            {
                _wasGliding = o.Gliding;
                GlideChanged?.Invoke(o.Gliding);
            }
        }

        /// <summary>Blocks khinh công (e.g. while stunned or dead) for this frame.</summary>
        public void Suppress()
        {
            if (_motor != null) _motor.FallSpeedCap = 0f;
            if (_wasGliding)
            {
                _wasGliding = false;
                GlideChanged?.Invoke(false);
            }
        }

        public void ResetState()
        {
            if (_state != null) _state.Reset();
            _prevJumpHeld = false;
            Suppress();
        }
    }
}
