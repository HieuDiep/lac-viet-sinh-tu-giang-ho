namespace LacViet.Core
{
    /// <summary>Read-only movement state combat needs (dodge i-frames), without depending on the Player module.</summary>
    public interface IMotorState
    {
        bool IsDodging { get; }
        bool IsInvulnerable { get; }
    }

    /// <summary>Vertical control used by khinh công (air jump, glide).</summary>
    public interface IAerialMotor
    {
        bool IsGrounded { get; }
        /// <summary>Current vertical speed, m/s (positive = up).</summary>
        float VerticalSpeed { get; }
        /// <summary>Sets vertical speed to <paramref name="speed"/> and leaves the ground.</summary>
        void LaunchVertical(float speed);
        /// <summary>Maximum fall speed while gliding, m/s. 0 = no cap (motor default).</summary>
        float FallSpeedCap { get; set; }
    }
}
