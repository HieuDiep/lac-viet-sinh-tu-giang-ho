using LacViet.Core;
using LacViet.Player;

namespace LacViet.Gameplay
{
    /// <summary>Exposes CharacterMotor to Combat through Core interfaces (Combat never references the Player module).</summary>
    public sealed class CharacterMotorAdapter : IMotorState, IAerialMotor
    {
        private readonly CharacterMotor _motor;

        public CharacterMotorAdapter(CharacterMotor motor) => _motor = motor;

        public bool IsDodging => _motor.IsDodging;
        public bool IsInvulnerable => _motor.IsInvulnerable;
        public bool IsGrounded => _motor.IsGrounded;
        public float VerticalSpeed => _motor.VerticalSpeed;
        public void LaunchVertical(float speed) => _motor.LaunchVertical(speed);
        public float FallSpeedCap { get => _motor.FallSpeedCap; set => _motor.FallSpeedCap = value; }
    }
}
