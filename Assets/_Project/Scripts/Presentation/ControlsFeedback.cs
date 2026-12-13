using LacViet.Combat;
using LacViet.Input.Touch;
using LacViet.Player;
using LacViet.Weapons;
using UnityEngine;

namespace LacViet.Presentation
{
    /// <summary>
    /// Drives the touch buttons' visual state from the player (T-091): dodge cool-down ring, dimmed dodge/block when
    /// stamina is short, jump dimmed in the air once khinh công is spent, pick-up glowing when a weapon is in reach.
    /// Read-only: it never presses buttons or changes what the input sources report.
    /// </summary>
    public sealed class ControlsFeedback : MonoBehaviour
    {
        [SerializeField] private TouchControls touch;
        [SerializeField] private TouchButton attackButton;
        [SerializeField] private TouchButton blockButton;
        [SerializeField] private TouchButton interactButton;
        [SerializeField] private TouchButton switchButton;

        private Fighter _fighter;
        private CharacterMotor _motor;
        private QingGongController _qingGong;
        private WeaponHolder _holder;
        private float _pickupTimer;

        public void Bind(GameObject player, TouchControls controls, TouchButton attack, TouchButton block, TouchButton interact, TouchButton switchWeapon)
        {
            touch = controls;
            attackButton = attack;
            blockButton = block;
            interactButton = interact;
            switchButton = switchWeapon;
            if (player == null) return;
            _fighter = player.GetComponent<Fighter>();
            _motor = player.GetComponent<CharacterMotor>();
            _qingGong = player.GetComponent<QingGongController>();
            _holder = player.GetComponent<WeaponHolder>();
        }

        private void Update()
        {
            if (touch == null || !touch.IsVisible) return;
            bool alive = _fighter == null || _fighter.IsAlive;
            float stamina = _fighter != null && _fighter.Stamina != null ? _fighter.Stamina.Current : float.MaxValue;
            CombatConfig cfg = _fighter != null ? _fighter.Config : null;

            TouchButton dodge = touch.DodgeButton;
            if (dodge != null && _motor != null && _motor.Config != null)
            {
                float cd = _motor.Config.dodgeCooldown > 0f ? _motor.DodgeCooldownRemaining / _motor.Config.dodgeCooldown : 0f;
                dodge.SetCooldown(cd);
                dodge.SetAvailable(alive && (cfg == null || stamina >= cfg.dodgeStaminaCost));
            }

            TouchButton jump = touch.JumpButton;
            if (jump != null && _motor != null)
            {
                bool can = _motor.IsGrounded;
                if (!can && _qingGong != null && _qingGong.Config != null && _qingGong.InnerPower != null)
                    can = _qingGong.AirJumpsUsed < _qingGong.Config.airJumps && _qingGong.InnerPower.Has(_qingGong.Config.airJumpCost);
                jump.SetAvailable(alive && can);
            }

            if (attackButton != null) attackButton.SetAvailable(alive && (_fighter == null || !_fighter.IsStunned));
            if (blockButton != null) blockButton.SetAvailable(alive && stamina > 1f);
            if (switchButton != null) switchButton.SetAvailable(alive);

            if (interactButton != null && _holder != null)
            {
                _pickupTimer -= Time.unscaledDeltaTime;
                if (_pickupTimer <= 0f)
                {
                    _pickupTimer = 0.15f; // nearest-pickup search is cheap but not free
                    interactButton.SetHighlighted(alive && _holder.NearbyPickup != null);
                }
            }
        }
    }
}
