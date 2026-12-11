using UnityEngine;

namespace LacViet.Player
{
    public interface ICharacterMotor
    {
        bool IsGrounded { get; }
        bool IsDodging { get; }
        bool IsInvulnerable { get; }
        Vector3 Velocity { get; }
    }
}
