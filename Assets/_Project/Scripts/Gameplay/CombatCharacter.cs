using LacViet.Combat;
using LacViet.Core;
using LacViet.Input;
using LacViet.Player;
using LacViet.Weapons;
using UnityEngine;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Wires one character's modules together without them knowing each other:
    /// CharacterMotor (M1) ← CombatInputGate ← raw IInputSource; Fighter ← motor dodge state;
    /// QingGongController ← motor vertical hooks. Also charges stamina for sprint/dodge.
    /// Used by both the player and bots.
    /// </summary>
    [DefaultExecutionOrder(-80)]
    [RequireComponent(typeof(CharacterMotor), typeof(Fighter))]
    public sealed class CombatCharacter : MonoBehaviour
    {
        [Tooltip("Raw movement input (PlayerInputSource or BotController).")]
        [SerializeField] private MonoBehaviour moveInputBehaviour;
        [SerializeField] private QingGongController qingGong;
        [Tooltip("Disable in tests that step components manually.")]
        [SerializeField] private bool autoTick = true;

        private CharacterMotor _motor;
        private Fighter _fighter;
        private WeaponHolder _holder;
        private CombatInputGate _gate;
        private CharacterMotorAdapter _adapter;
        private bool _wired;

        public CombatInputGate Gate => _gate;
        public CharacterMotor Motor => _motor;
        public Fighter Fighter => _fighter;
        public QingGongController QingGong => qingGong;
        public bool AutoTick { get => autoTick; set => autoTick = value; }

        /// <summary>Stores serialized references only (editor scene building); wiring happens in Start.</summary>
        public void SetReferences(MonoBehaviour rawMoveInput, QingGongController qingGongController)
        {
            moveInputBehaviour = rawMoveInput;
            qingGong = qingGongController;
        }

        /// <summary>Explicit wiring (scene builder, tests). Components must already be set up.</summary>
        public void Setup(IInputSource rawMoveInput, QingGongController qingGongController)
        {
            moveInputBehaviour = rawMoveInput as MonoBehaviour;
            qingGong = qingGongController;
            Wire(rawMoveInput);
        }

        private void Start()
        {
            if (!_wired) Wire(moveInputBehaviour as IInputSource);
        }

        private void Wire(IInputSource raw)
        {
            _motor = GetComponent<CharacterMotor>();
            _fighter = GetComponent<Fighter>();
            _holder = GetComponent<WeaponHolder>();
            if (qingGong == null) qingGong = GetComponent<QingGongController>();

            if (_wired)
            {
                _motor.Dodged -= OnDodged;
                _fighter.Died -= OnDied;
            }

            _gate = new CombatInputGate(raw, _fighter);
            _adapter = new CharacterMotorAdapter(_motor);
            _motor.SetInputSource(_gate);
            _fighter.SetMotorState(_adapter);
            if (qingGong != null) qingGong.SetMotor(_adapter);

            _motor.Dodged += OnDodged;
            _fighter.Died += OnDied;
            _wired = true;
        }

        private void OnDestroy()
        {
            if (!_wired) return;
            if (_motor != null) _motor.Dodged -= OnDodged;
            if (_fighter != null) _fighter.Died -= OnDied;
        }

        private void OnDodged()
        {
            _fighter.CancelAttack();
            _fighter.Stamina.Spend(_fighter.Config.dodgeStaminaCost);
        }

        private void OnDied()
        {
            if (qingGong != null)
            {
                qingGong.Blocked = true;
                qingGong.Suppress();
            }
            if (_holder != null) _holder.DropAll();
        }

        private void Update()
        {
            if (autoTick) Tick(Time.deltaTime);
        }

        /// <summary>Per-frame bookkeeping (sprint stamina). Call manually in tests that step components by hand.</summary>
        public void Tick(float dt)
        {
            if (!_wired || _fighter.Health == null || !_fighter.IsAlive || dt <= 0f) return;

            if (qingGong != null) qingGong.Blocked = _fighter.IsStunned || _fighter.IsCommitted || _fighter.IsBlocking;

            // Sprinting costs stamina only while actually moving faster than walking.
            if (_gate.SprintHeld && _motor.IsGrounded)
            {
                Vector3 v = _motor.Velocity;
                v.y = 0f;
                if (v.magnitude > _motor.Config.walkSpeed * 1.05f)
                    _fighter.Stamina.Spend(_fighter.Config.sprintStaminaPerSecond * dt);
            }
        }
    }
}
