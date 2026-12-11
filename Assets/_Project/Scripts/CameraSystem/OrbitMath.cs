using UnityEngine;

namespace LacViet.CameraSystem
{
    public static class OrbitMath
    {
        public static float ClampPitch(float pitch, float min, float max) => Mathf.Clamp(pitch, min, max);

        /// <summary>Wraps yaw into [0, 360) so it never grows without bound.</summary>
        public static float WrapYaw(float yaw) => Mathf.Repeat(yaw, 360f);

        /// <summary>Camera rotation for a yaw/pitch pair (positive pitch looks down at the target from above).</summary>
        public static Quaternion Rotation(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>Unobstructed camera position behind the pivot.</summary>
        public static Vector3 DesiredPosition(Vector3 pivot, float yaw, float pitch, float distance, float shoulder)
        {
            Quaternion rot = Rotation(yaw, pitch);
            return pivot + rot * new Vector3(shoulder, 0f, -distance);
        }
    }
}
