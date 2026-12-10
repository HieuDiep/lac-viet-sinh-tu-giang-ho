using UnityEngine;

namespace LacViet.Core
{
    /// <summary>
    /// Combat/interaction intent for one frame, complementing LacViet.Input.IInputSource (movement).
    /// Implemented by the human input (PlayerActionInput) and by bots (BotController), so both fight with the same rules.
    /// "Pressed" values are true for exactly one frame.
    /// </summary>
    public interface IActionInputSource
    {
        bool AttackPressed { get; }
        bool HeavyAttackPressed { get; }
        bool BlockHeld { get; }
        bool InteractPressed { get; }
        bool SwitchWeaponPressed { get; }
        /// <summary>Jump button held (khinh công: glide). Edge = air jump.</summary>
        bool JumpHeld { get; }
        /// <summary>World-space direction the fighter wants to face when attacking/blocking. Zero = keep body facing.</summary>
        Vector3 AimDirection { get; }
    }
}
