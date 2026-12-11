using System.Collections.Generic;
using UnityEngine;

namespace LacViet.CameraSystem
{
    [CreateAssetMenu(menuName = "LacViet/Config/Camera Config", fileName = "CameraConfig")]
    public sealed class CameraConfig : ScriptableObject
    {
        [Header("Orbit")]
        [Tooltip("Pivot offset from the target's root (roughly head/shoulder height).")]
        public Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        [Tooltip("Sideways offset of the camera from the pivot (over-the-shoulder). 0 = centred.")]
        public float shoulderOffset = 0.35f;
        [Min(0.1f)] public float distance = 4f;
        [Range(-89f, 0f)] public float minPitch = -35f;
        [Range(0f, 89f)] public float maxPitch = 70f;
        [Range(-89f, 89f)] public float startPitch = 15f;

        [Header("Smoothing")]
        [Tooltip("How quickly the pivot follows the target (higher = tighter).")]
        [Min(0.1f)] public float followSharpness = 25f;
        [Tooltip("How quickly the camera returns to full distance after an obstruction clears (m/s).")]
        [Min(0.1f)] public float distanceRecoverSpeed = 6f;

        [Header("Collision")]
        [Tooltip("Radius of the sphere used to keep the camera out of geometry (>= camera near plane).")]
        [Min(0.01f)] public float collisionRadius = 0.25f;
        [Tooltip("Extra gap kept between camera and obstacles.")]
        [Min(0f)] public float collisionPadding = 0.05f;
        public LayerMask collisionLayers = ~(1 << 2); // everything except Ignore Raycast

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (minPitch > maxPitch) errors.Add("minPitch must be <= maxPitch");
            if (collisionRadius <= 0f) errors.Add("collisionRadius must be > 0");
            return errors;
        }
    }
}
