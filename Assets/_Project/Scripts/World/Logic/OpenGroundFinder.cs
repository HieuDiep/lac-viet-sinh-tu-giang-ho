using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>
    /// Finds walkable spots for gameplay objects (beast dens, supply jars, the escape landing) near a wanted point on
    /// the generated map (T-093): dry, gentle, inside the play boundary, off the roads and clear of buildings, karsts
    /// and trees. Deterministic spiral search, so scene builds are repeatable.
    /// </summary>
    public sealed class OpenGroundFinder
    {
        private readonly HaLongHeightField _f;
        private readonly IList<(MapPoint center, float radius)> _keepouts;
        private readonly List<MapPoint> _taken = new List<MapPoint>();

        public OpenGroundFinder(HaLongHeightField field, IList<(MapPoint center, float radius)> keepouts)
        {
            _f = field ?? throw new ArgumentNullException(nameof(field));
            _keepouts = keepouts ?? new List<(MapPoint, float)>();
        }

        public IReadOnlyList<MapPoint> Taken => _taken;

        public bool IsOpen(MapPoint p, float clearance, float maxSlope, float minHeight, float pathClear)
        {
            HaLongMapSettings s = _f.Settings;
            if (p.Length > s.BoundaryRadius - 20f) return false;
            if (_f.Height(p.x, p.z) < s.waterLevel + minHeight) return false;
            if (_f.SlopeDegrees(p.x, p.z) > maxSlope) return false;
            if (_f.DistanceToPaths(p) < pathClear) return false;
            if (_f.DistanceToStreams(p) < 3f) return false;
            foreach (var k in _keepouts)
                if (MapPoint.Distance(p, k.center) < k.radius + clearance) return false;
            foreach (MapPoint t in _taken)
                if (MapPoint.Distance(p, t) < clearance * 2f + 4f) return false;
            return true;
        }

        /// <summary>
        /// First open spot on rings around <paramref name="wanted"/> out to <paramref name="maxRadius"/>, marked as
        /// taken so later calls keep their distance. Throws if nothing fits (the map config changed too much).
        /// </summary>
        public MapPoint Find(MapPoint wanted, float maxRadius = 60f, float clearance = 2.5f, float maxSlope = 16f,
                             float minHeight = 0.8f, float pathClear = 1.5f)
        {
            for (float r = 0f; r <= maxRadius; r += 3f)
            {
                int steps = r < 1f ? 1 : Math.Max(8, (int)(2f * Math.PI * r / 4f));
                for (int k = 0; k < steps; k++)
                {
                    float a = k * 2f * (float)Math.PI / steps;
                    var p = new MapPoint(wanted.x + (float)Math.Cos(a) * r, wanted.z + (float)Math.Sin(a) * r);
                    if (!IsOpen(p, clearance, maxSlope, minHeight, pathClear)) continue;
                    _taken.Add(p);
                    return p;
                }
            }
            throw new InvalidOperationException($"No open ground within {maxRadius} m of {wanted}");
        }

        /// <summary>Marks a spot as used (e.g. a spawn point) so found spots keep their distance from it.</summary>
        public void Reserve(MapPoint p) => _taken.Add(p);

        public float HeightAt(MapPoint p) => _f.Height(p.x, p.z);
    }
}
