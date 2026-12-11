using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>Geometry for melee swings.</summary>
    public static class MeleeHitMath
    {
        /// <summary>
        /// True when a target centred at <paramref name="target"/> with horizontal radius <paramref name="targetRadius"/>
        /// lies within <paramref name="range"/> and inside the horizontal arc around <paramref name="forward"/>.
        /// </summary>
        public static bool InAttackCone(Vector3 origin, Vector3 forward, Vector3 target, float range, float arcDegrees,
            float targetRadius, float maxHeightDifference)
        {
            if (Mathf.Abs(target.y - origin.y) > maxHeightDifference) return false;

            Vector3 to = target - origin;
            to.y = 0f;
            float dist = to.magnitude;
            if (dist - targetRadius > range) return false;
            if (dist <= targetRadius) return true; // overlapping: always hit

            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) return false;
            float half = arcDegrees * 0.5f;
            if (half >= 180f) return true;

            // Widen the arc by the angle the target's radius covers at this distance.
            float angle = Vector3.Angle(forward, to);
            float radiusAngle = Mathf.Asin(Mathf.Clamp01(targetRadius / dist)) * Mathf.Rad2Deg;
            return angle <= half + radiusAngle;
        }

        /// <summary>True when <paramref name="toAttacker"/> lies within the frontal block arc of <paramref name="forward"/>.</summary>
        public static bool IsFacing(Vector3 forward, Vector3 toAttacker, float arcDegrees)
        {
            forward.y = 0f;
            toAttacker.y = 0f;
            if (toAttacker.sqrMagnitude < 1e-6f) return true;
            if (forward.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(forward, toAttacker) <= arcDegrees * 0.5f;
        }
    }
}
