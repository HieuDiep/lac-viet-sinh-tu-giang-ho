using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>
    /// Paints the top-down map picture used by the minimap and the full map (T-091) straight from the height field:
    /// sea shaded by depth, beach, grass, forest, rice, rock, roads, streams, building roofs, with hill shading from
    /// the north-west and contour lines every <see cref="ContourStep"/> metres. Pure C#: returns RGBA bytes
    /// (row 0 = south), the editor saves them as a PNG so nothing is computed on the phone.
    /// </summary>
    public static class MinimapBaker
    {
        public const float ContourStep = 8f;

        private static readonly byte[] DeepSea = { 0x2c, 0x5e, 0x7a };
        private static readonly byte[] ShallowSea = { 0x4f, 0x9b, 0xa6 };
        private static readonly byte[] Shore = { 0x8c, 0xc7, 0xb9 };
        private static readonly byte[] SandC = { 0xe0, 0xcf, 0x9a };
        private static readonly byte[] GrassC = { 0x7e, 0xa8, 0x5a };
        private static readonly byte[] GrassLightC = { 0x9a, 0xbb, 0x67 };
        private static readonly byte[] GrassDarkC = { 0x5f, 0x8a, 0x47 };
        private static readonly byte[] ForestC = { 0x3e, 0x6f, 0x3a };
        private static readonly byte[] RiceC = { 0xb6, 0xc9, 0x5c };
        private static readonly byte[] MudC = { 0x8a, 0x77, 0x55 };
        private static readonly byte[] RockC = { 0x8f, 0x8a, 0x80 };
        private static readonly byte[] PathC = { 0xd9, 0xbf, 0x8a };
        private static readonly byte[] CourtyardC = { 0xc9, 0xb2, 0x86 };
        private static readonly byte[] StreamC = { 0x4a, 0x8f, 0xb8 };
        private static readonly byte[] RoofC = { 0x8e, 0x3b, 0x2b };

        /// <summary>RGBA32 pixels, width = height = <paramref name="size"/>.</summary>
        /// <param name="roofs">Building footprints (centre, radius) drawn as roofs; may be null.</param>
        public static byte[] Bake(HaLongHeightField field, MapFrame frame, int size, IList<(MapPoint center, float radius)> roofs)
        {
            if (field == null) throw new ArgumentNullException(nameof(field));
            if (size < 8) throw new ArgumentOutOfRangeException(nameof(size));
            HaLongMapSettings s = field.Settings;
            float px = frame.Size / size;
            var heights = new float[(size + 1) * (size + 1)];
            for (int j = 0; j <= size; j++)
            for (int i = 0; i <= size; i++)
            {
                MapPoint w = frame.ToWorld(new MapPoint((float)i / size, (float)j / size));
                heights[j * (size + 1) + i] = field.Height(w.x, w.z);
            }

            var rgba = new byte[size * size * 4];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float h00 = heights[j * (size + 1) + i], h10 = heights[j * (size + 1) + i + 1];
                float h01 = heights[(j + 1) * (size + 1) + i], h11 = heights[(j + 1) * (size + 1) + i + 1];
                float h = (h00 + h10 + h01 + h11) * 0.25f;
                float dx = (h10 + h11 - h00 - h01) * 0.5f / px;
                float dz = (h01 + h11 - h00 - h10) * 0.5f / px;
                float slope = (float)(Math.Atan(Math.Sqrt(dx * dx + dz * dz)) * MapMath.Rad2Deg);
                MapPoint w = frame.ToWorld(new MapPoint((i + 0.5f) / size, (j + 0.5f) / size));

                byte[] c;
                float shade = 1f;
                if (h < s.waterLevel + 0.05f)
                {
                    bool inlandWater = field.Inland(w.x, w.z) > 0f && field.DistanceToStreams(w) < 9f;
                    if (inlandWater) c = StreamC;
                    else
                    {
                        float depth = s.waterLevel - h;
                        c = depth < 0.6f ? Shore : depth < s.wadeDepth + 0.6f ? ShallowSea : DeepSea;
                    }
                    if (!field.InsideBoundary(w.x, w.z)) shade = 0.82f; // outside the play area: darker sea
                }
                else
                {
                    c = ColourOf(field.Surface(w.x, h, w.z, slope));
                    // Lambert-ish hill shading, light from the north-west and above.
                    float nx = -dx, nz = -dz, ny = 1f;
                    float inv = 1f / (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
                    const float lx = -0.5f, ly = 0.7f, lz = 0.5f;
                    float lambert = (nx * lx + ny * ly + nz * lz) * inv / 0.995f;
                    shade = 0.72f + 0.38f * MapMath.Clamp01(lambert);
                    // Contour line where a multiple of ContourStep passes through the pixel.
                    float lo = Math.Min(Math.Min(h00, h10), Math.Min(h01, h11));
                    float hi = Math.Max(Math.Max(h00, h10), Math.Max(h01, h11));
                    if (Math.Floor(lo / ContourStep) != Math.Floor(hi / ContourStep) && hi > ContourStep * 0.5f) shade *= 0.86f;
                }

                if (roofs != null)
                    for (int r = 0; r < roofs.Count; r++)
                        if (MapPoint.Distance(w, roofs[r].center) < roofs[r].radius * 0.75f) { c = RoofC; shade = 1f; break; }

                int o = (j * size + i) * 4;
                rgba[o] = Mul(c[0], shade);
                rgba[o + 1] = Mul(c[1], shade);
                rgba[o + 2] = Mul(c[2], shade);
                rgba[o + 3] = 255;
            }
            return rgba;
        }

        private static byte Mul(byte v, float k) => (byte)Math.Max(0, Math.Min(255, (int)Math.Round(v * k)));

        private static byte[] ColourOf(SurfaceKind k)
        {
            switch (k)
            {
                case SurfaceKind.Sand: return SandC;
                case SurfaceKind.GrassLight: return GrassLightC;
                case SurfaceKind.GrassDark: return GrassDarkC;
                case SurfaceKind.Forest: return ForestC;
                case SurfaceKind.Rice: return RiceC;
                case SurfaceKind.Mud: return MudC;
                case SurfaceKind.Rock:
                case SurfaceKind.RockLight: return RockC;
                case SurfaceKind.Path:
                case SurfaceKind.PathEdge: return PathC;
                case SurfaceKind.Courtyard: return CourtyardC;
                case SurfaceKind.Seabed:
                case SurfaceKind.DeepSeabed: return ShallowSea;
                default: return GrassC;
            }
        }

        /// <summary>Building footprints from a layout: keep-outs at least <paramref name="minRadius"/> wide
        /// (houses, pavilions, gates), not trees or rocks.</summary>
        public static List<(MapPoint center, float radius)> Roofs(HaLongLayout layout, float minRadius = 4.1f, float maxRadius = 7f)
        {
            var list = new List<(MapPoint, float)>();
            foreach (var k in layout.Keepouts)
                if (k.radius >= minRadius && k.radius <= maxRadius) list.Add(k);
            return list;
        }
    }
}
