using UnityEngine;

namespace LacViet.Input
{
    /// <summary>
    /// Per-frame control intent. Players (keyboard/mouse, gamepad, touch) and bots
    /// all drive characters through this interface.
    /// </summary>
    public interface IInputSource
    {
        /// <summary>Planar move intent, each axis in [-1, 1], magnitude clamped to 1.</summary>
        Vector2 Move { get; }

        /// <summary>Camera rotation requested this frame, in degrees (x = yaw, y = pitch, positive = look up).</summary>
        Vector2 Look { get; }

        bool SprintHeld { get; }

        /// <summary>True only on the frame the jump was pressed.</summary>
        bool JumpPressed { get; }

        /// <summary>True only on the frame the dodge was pressed.</summary>
        bool DodgePressed { get; }
    }
}
