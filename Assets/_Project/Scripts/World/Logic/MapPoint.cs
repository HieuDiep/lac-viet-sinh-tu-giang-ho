using System;

namespace LacViet.World
{
    /// <summary>A point on the map plane (metres; x east, z north). Plain data so the map logic runs without Unity.</summary>
    [Serializable]
    public struct MapPoint
    {
        public float x;
        public float z;

        public MapPoint(float x, float z)
        {
            this.x = x;
            this.z = z;
        }

        public float Length => (float)Math.Sqrt(x * x + z * z);

        public static MapPoint operator +(MapPoint a, MapPoint b) => new MapPoint(a.x + b.x, a.z + b.z);
        public static MapPoint operator -(MapPoint a, MapPoint b) => new MapPoint(a.x - b.x, a.z - b.z);
        public static MapPoint operator *(MapPoint a, float k) => new MapPoint(a.x * k, a.z * k);

        public static float Distance(MapPoint a, MapPoint b) => (a - b).Length;

        public MapPoint Normalized
        {
            get
            {
                float l = Length;
                return l > 1e-6f ? new MapPoint(x / l, z / l) : new MapPoint(0f, 0f);
            }
        }

        public override string ToString() => $"({x:F1}, {z:F1})";
    }

    /// <summary>Small float helpers that behave like UnityEngine.Mathf but need no engine.</summary>
    public static class MapMath
    {
        public const float Deg2Rad = (float)(Math.PI / 180.0);
        public const float Rad2Deg = (float)(180.0 / Math.PI);

        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            if (edge1 == edge0) return x < edge0 ? 0f : 1f;
            float t = Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Distance from p to the segment ab, and the parameter t (0..1) of the closest point.</summary>
        public static float DistanceToSegment(MapPoint p, MapPoint a, MapPoint b, out float t)
        {
            float abx = b.x - a.x, abz = b.z - a.z;
            float len2 = abx * abx + abz * abz;
            t = len2 > 1e-9f ? Clamp01(((p.x - a.x) * abx + (p.z - a.z) * abz) / len2) : 0f;
            float cx = a.x + abx * t - p.x, cz = a.z + abz * t - p.z;
            return (float)Math.Sqrt(cx * cx + cz * cz);
        }

        public static float DistanceToPolyline(MapPoint p, MapPoint[] line)
        {
            if (line == null || line.Length == 0) return float.MaxValue;
            if (line.Length == 1) return MapPoint.Distance(p, line[0]);
            float best = float.MaxValue;
            for (int i = 0; i < line.Length - 1; i++)
            {
                float d = DistanceToSegment(p, line[i], line[i + 1], out _);
                if (d < best) best = d;
            }
            return best;
        }

        /// <summary>Intersection of segments p1p2 and q1q2, if any.</summary>
        public static bool SegmentIntersection(MapPoint p1, MapPoint p2, MapPoint q1, MapPoint q2, out MapPoint hit)
        {
            hit = default(MapPoint);
            float rx = p2.x - p1.x, rz = p2.z - p1.z;
            float sx = q2.x - q1.x, sz = q2.z - q1.z;
            float denom = rx * sz - rz * sx;
            if (Math.Abs(denom) < 1e-9f) return false;
            float qpx = q1.x - p1.x, qpz = q1.z - p1.z;
            float t = (qpx * sz - qpz * sx) / denom;
            float u = (qpx * rz - qpz * rx) / denom;
            if (t < 0f || t > 1f || u < 0f || u > 1f) return false;
            hit = new MapPoint(p1.x + rx * t, p1.z + rz * t);
            return true;
        }

        /// <summary>Yaw in degrees (Unity convention: 0 = +z, 90 = +x) of a direction on the map.</summary>
        public static float YawOf(MapPoint dir) => (float)Math.Atan2(dir.x, dir.z) * Rad2Deg;
    }
}
