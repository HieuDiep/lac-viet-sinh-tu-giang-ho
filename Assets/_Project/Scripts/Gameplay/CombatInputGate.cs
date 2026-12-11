using LacViet.Combat;
using LacViet.Input;
using UnityEngine;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Sits between the raw movement input and the CharacterMotor: combat state decides what movement is allowed.
    /// Attacking (windup/active), stunned or dead → no movement; blocking → slowed, no sprint/jump;
    /// sprint and dodge need stamina. M1 motor code stays untouched.
    /// </summary>
    public sealed class CombatInputGate : IInputSource
    {
        private readonly Fighter _fighter;
        private IInputSource _raw;

        public CombatInputGate(IInputSource raw, Fighter fighter)
        {
            _raw = raw;
            _fighter = fighter;
        }

        public IInputSource Raw => _raw;
        public void SetRaw(IInputSource raw) => _raw = raw;

        private bool Ready => _raw != null && _fighter != null && _fighter.Health != null;
        private bool Locked => !Ready || !_fighter.IsAlive || _fighter.IsStunned || _fighter.IsCommitted;
        private CombatConfig Cfg => _fighter.Config;

        public Vector2 Move
        {
            get
            {
                if (Locked) return Vector2.zero;
                Vector2 m = _raw.Move;
                return _fighter.IsBlocking ? m * Cfg.blockMoveMultiplier : m;
            }
        }

        public Vector2 Look => _raw != null ? _raw.Look : Vector2.zero;

        public bool SprintHeld => !Locked && _raw.SprintHeld && !_fighter.IsBlocking && !_fighter.IsAttacking && !_fighter.Stamina.IsEmpty;

        public bool JumpPressed => !Locked && _raw.JumpPressed && !_fighter.IsBlocking;

        public bool DodgePressed => !Locked && _raw.DodgePressed && _fighter.Stamina.Has(Cfg.dodgeStaminaCost);
    }
}
