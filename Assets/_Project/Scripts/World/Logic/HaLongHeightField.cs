using System;

namespace LacViet.World
{
    /// <summary>Palette swatch a terrain triangle is painted with (see <see cref="PaletteSwatch"/>).</summary>
    public enum SurfaceKind
    {
        Grass,
        GrassLight,
        GrassDark,
        Forest,
        Sand,
        Mud,
        Path,
        PathEdge,
        Rock,
        RockLight,
        Rice,
        Courtyard,
        Seabed,
        DeepSeabed,
    }

    /// <summary>
    /// The Hạ Long island as a pure height function h(x, z) plus surface classification. Deterministic for a given
    /// <see cref="HaLongMapSettings"/>; no UnityEngine calls, so EditMode tests (and a future server) can query it.
    /// Layering: sea floor / beach / rolling lowland + hills → rice terraces → flattened plateaus → ponds → streams.
    /// </summary>
    public sealed class HaLongHeightField
    {
        private readonly HaLongMapSettings _s;
        private readonly float[] _flatTargets;

        public HaLongMapSettings Settings => _s;
        public float BoundaryRadius => _s.BoundaryRadius;

        public HaLongHeightField(HaLongMapSettings settings)
        {
            _s = settings ?? throw new ArgumentNullException(nameof(settings));
            _flatTargets = new float[_s.flats.Count];
            for (int i = 0; i < _s.flats.Count; i++)
            {
                FlatSpec f = _s.flats[i];
                _flatTargets[i] = f.useNaturalHeight ? HeightBeforeFlats(f.center.x, f.center.z) : f.height;
            }
        }

        // ------------------------------------------------------------------ coast

        /// <summary>Distance from the island centre to the coastline in the direction of (x, z).</summary>
        public float CoastRadius(float x, float z)
        {
            float d = (float)Math.Sqrt(x * x + z * z);
            float cx = d > 1e-4f ? x / d : 1f, cz = d > 1e-4f ? z / d : 0f;
            float k = _s.coastNoiseFrequency;
            float n = ValueNoise.Fbm(cx * k + 17.3f, cz * k - 4.1f, _s.seed + 11, 3);
            return _s.islandRadius + _s.coastNoiseAmplitude * n;
        }

        /// <summary>Signed metres from the coastline: positive inland, negative out at sea.</summary>
        public float Inland(float x, float z) => CoastRadius(x, z) - (float)Math.Sqrt(x * x + z * z);

        /// <summary>Point on the coastline in the direction of dir, moved out to sea by offshore metres.</summary>
        public MapPoint CoastPoint(MapPoint dir, float offshore)
        {
            MapPoint n = dir.Normalized;
            float r = CoastRadius(n.x, n.z) + offshore;
            return new MapPoint(n.x * r, n.z * r);
        }

        // ------------------------------------------------------------------ height

        public float Height(float x, float z)
        {
            float h = HeightBeforeFlats(x, z);
            for (int i = 0; i < _s.flats.Count; i++)
            {
                FlatSpec f = _s.flats[i];
                float d = MapPoint.Distance(new MapPoint(x, z), f.center);
                float w = 1f - MapMath.SmoothStep(f.radius, f.radius + f.blend, d);
                if (w > 0f) h = h + (_flatTargets[i] - h) * w;
            }
            var p = new MapPoint(x, z);
            foreach (PondSpec pond in _s.ponds)
            {
                float d = MapPoint.Distance(p, pond.center);
                if (d < pond.radius + pond.bank)
                    h = Math.Min(h, Carve(h, _s.waterLevel - pond.depth, d, pond.radius, pond.bank));
            }
            foreach (LineSpec st in _s.streams)
            {
                float d = MapMath.DistanceToPolyline(p, st.points);
                if (d < st.halfWidth + st.bank)
                    h = Math.Min(h, Carve(h, _s.waterLevel - st.depth, d, st.halfWidth, st.bank));
            }
            return h;
        }

        private static float Carve(float h, float bed, float d, float inner, float bank)
            => bed + (h - bed) * MapMath.SmoothStep(inner, inner + bank, d);

        private float HeightBeforeFlats(float x, float z)
        {
            float wl = _s.waterLevel;
            float dist = (float)Math.Sqrt(x * x + z * z);
            float inland = CoastRadius(x, z) - dist;
            float shore = wl - _s.shoreDepth;
            if (inland < 0f)
            {
                float off = -inland;
                float h = shore - off * 0.04f;
                h = Math.Max(h, wl - _s.wadeDepth);
                float b = _s.BoundaryRadius;
                if (dist > b) h -= (_s.deepDepth - _s.wadeDepth) * MapMath.SmoothStep(b, b + 50f, dist);
                return h;
            }

            float beachH = shore + (_s.beachTop + _s.shoreDepth) * MapMath.SmoothStep(0f, _s.beachWidth, inland);
            float interiorT = MapMath.SmoothStep(_s.beachWidth * 0.6f, _s.beachWidth * 2.5f, inland);
            if (interiorT <= 0f) return beachH;

            float rolling = _s.lowlandHeight +
                            _s.rollingAmplitude * ValueNoise.Fbm(x * _s.rollingScale, z * _s.rollingScale, _s.seed, 4);
            float hills = 0f;
            foreach (HillSpec hill in _s.hills)
            {
                float dx = x - hill.center.x, dz = z - hill.center.z;
                float q = (dx * dx + dz * dz) / (hill.radius * hill.radius);
                if (q > 4f) continue;
                float dome = (float)Math.Exp(-3f * q);
                float crag = hill.ruggedness > 0f
                    ? 1f + hill.ruggedness * ValueNoise.Fbm(x / 22f, z / 22f, _s.seed + 101, 3)
                    : 1f;
                hills += hill.height * dome * crag;
            }
            float inner = rolling + hills;
            float h2 = beachH + (inner - beachH) * interiorT;

            var p = new MapPoint(x, z);
            foreach (TerraceSpec t in _s.terraces)
            {
                float d = MapPoint.Distance(p, t.center);
                float w = 1f - MapMath.SmoothStep(t.radius * 0.82f, t.radius, d);
                if (w <= 0f) continue;
                // roads climb the terraces as a ramp instead of crossing the steep risers
                w *= MapMath.SmoothStep(0.5f, 7f, DistanceToPaths(p));
                if (w <= 0f) continue;
                float baseStep = (float)Math.Floor(h2 / t.step) * t.step;
                float frac = (h2 - baseStep) / t.step;
                float q = baseStep + MapMath.SmoothStep(0.78f, 1f, frac) * t.step;
                h2 = h2 + (q - h2) * w;
            }
            return h2;
        }

        /// <summary>Steepness in degrees from central differences over one terrain cell.</summary>
        public float SlopeDegrees(float x, float z)
        {
            float e = _s.cellSize * 0.5f;
            float dx = (Height(x + e, z) - Height(x - e, z)) / (2f * e);
            float dz = (Height(x, z + e) - Height(x, z - e)) / (2f * e);
            return (float)Math.Atan(Math.Sqrt(dx * dx + dz * dz)) * MapMath.Rad2Deg;
        }

        // ------------------------------------------------------------------ queries

        public bool IsUnderwater(float x, float z, float margin = 0.05f) => Height(x, z) < _s.waterLevel + margin;
        public bool InsideBoundary(float x, float z) => x * x + z * z < BoundaryRadius * BoundaryRadius;

        public float DistanceToPaths(MapPoint p)
        {
            float best = float.MaxValue;
            foreach (LineSpec l in _s.paths)
                best = Math.Min(best, MapMath.DistanceToPolyline(p, l.points) - l.halfWidth);
            return best;
        }

        public float DistanceToStreams(MapPoint p)
        {
            float best = float.MaxValue;
            foreach (LineSpec l in _s.streams)
                best = Math.Min(best, MapMath.DistanceToPolyline(p, l.points) - l.halfWidth);
            foreach (PondSpec pond in _s.ponds)
                best = Math.Min(best, MapPoint.Distance(p, pond.center) - pond.radius);
            return best;
        }

        public bool InTerraces(MapPoint p, float shrink = 0f)
        {
            foreach (TerraceSpec t in _s.terraces)
                if (MapPoint.Distance(p, t.center) < t.radius * 0.82f - shrink) return true;
            return false;
        }

        /// <summary>Weight (0..1) of being inside a landmark of the given kind (1 at centre, 0 at radius).</summary>
        public float LandmarkWeight(MapPoint p, LandmarkKind kind)
        {
            float w = 0f;
            foreach (LandmarkSpec l in _s.landmarks)
            {
                if (l.kind != kind || l.offshore > 0f) continue;
                w = Math.Max(w, 1f - MapMath.SmoothStep(l.radius * 0.6f, l.radius, MapPoint.Distance(p, l.center)));
            }
            return w;
        }

        /// <summary>Surface for a terrain triangle with centroid (x, y, z) and the given slope.</summary>
        public SurfaceKind Surface(float x, float y, float z, float slopeDeg)
        {
            var p = new MapPoint(x, z);
            float inland = Inland(x, z);
            if (y < _s.waterLevel + 0.05f)
            {
                if (inland > 0f && DistanceToStreams(p) < 9f) return SurfaceKind.Mud;
                return y < _s.waterLevel - _s.wadeDepth - 0.5f ? SurfaceKind.DeepSeabed : SurfaceKind.Seabed;
            }
            if (slopeDeg > 40f) return SurfaceKind.Rock;
            if (DistanceToStreams(p) < 4f) return SurfaceKind.Mud;
            float pd = DistanceToPaths(p);
            if (pd < 0f) return SurfaceKind.Path;
            if (inland < _s.beachWidth * 0.9f && y < _s.beachTop + 0.7f) return SurfaceKind.Sand;
            if (slopeDeg > 31f) return SurfaceKind.RockLight;
            if (pd < 1.3f) return SurfaceKind.PathEdge;

            foreach (FlatSpec f in _s.flats)
                if (f.name == "Làng" && MapPoint.Distance(p, f.center) < 13f) return SurfaceKind.Courtyard;
            if (InTerraces(p)) return slopeDeg < 9f ? SurfaceKind.Rice : SurfaceKind.Mud;
            if (LandmarkWeight(p, LandmarkKind.BambooForest) > 0.35f) return SurfaceKind.Forest;

            float n = ValueNoise.Fbm(x / 45f, z / 45f, _s.seed + 7, 2);
            if (y > 28f) return n > 0f ? SurfaceKind.GrassLight : SurfaceKind.GrassDark;
            if (n < -0.28f) return SurfaceKind.GrassDark;
            if (n > 0.32f) return SurfaceKind.GrassLight;
            return SurfaceKind.Grass;
        }
    }
}
