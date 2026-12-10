using UnityEngine;

namespace LacViet.Player
{
    /// <summary>Pure movement formulas, free of scene state so they can be unit tested and reused on a server.</summary>
    public static class MovementMath
    {
        /// <summary>v = sqrt(2 g h): take-off speed that reaches height h under gravity g.</summary>
        public static float JumpVelocity(float height, float gravity)
        {
            if (height <= 0f || gravity <= 0f) return 0f;
            return Mathf.Sqrt(2f * gravity * height);
        }

        /// <summary>Converts a 2D stick input into a world direction on the XZ plane, relative to a view yaw (degrees).</summary>
        public static Vector3 ViewRelativeDirection(Vector2 input, float viewYawDegrees)
        {
            Vector2 clamped = Vector2.ClampMagnitude(input, 1f);
            Quaternion yaw = Quaternion.Euler(0f, viewYawDegrees, 0f);
            Vector3 dir = yaw * new Vector3(clamped.x, 0f, clamped.y);
            dir.y = 0f;
            return dir;
        }

        /// <summary>Moves the horizontal velocity towards a target with an acceleration limit (m/s²).</summary>
        public static Vector3 StepHorizontalVelocity(Vector3 current, Vector3 target, float acceleration, float dt)
        {
            current.y = 0f;
            target.y = 0f;
            return Vector3.MoveTowards(current, target, acceleration * dt);
        }

        /// <summary>One gravity step, limited to the terminal fall speed.</summary>
        public static float ApplyGravity(float verticalSpeed, float gravity, float maxFallSpeed, float dt)
        {
            return Mathf.Max(verticalSpeed - gravity * dt, -maxFallSpeed);
        }
    }
}
