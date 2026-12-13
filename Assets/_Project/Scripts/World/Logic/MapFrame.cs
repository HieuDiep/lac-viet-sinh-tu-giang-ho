using System;

namespace LacViet.World
{
    /// <summary>
    /// The square of the world a map picture covers, and the maths between world x/z and map coordinates (T-091).
    /// u grows east (+x), v grows north (+z); (0,0) is the south-west corner, as in a Unity texture.
    /// </summary>
    [Serializable]
    public struct MapFrame
    {
        public float centerX;
        public float centerZ;
        public float halfExtent;

        public MapFrame(float centerX, float centerZ, float halfExtent)
        {
            this.centerX = centerX;
            this.centerZ = centerZ;
            this.halfExtent = halfExtent;
        }

        public float Size => 2f * halfExtent;

        /// <summary>Frame covering the whole play boundary of a map plus a margin of sea.</summary>
        public static MapFrame ForMap(HaLongMapSettings s, float seaMargin = 40f)
            => new MapFrame(0f, 0f, Math.Min(s.halfSize, s.BoundaryRadius + seaMargin));

        public MapPoint ToUv(MapPoint world)
            => new MapPoint((world.x - centerX + halfExtent) / Size, (world.z - centerZ + halfExtent) / Size);

        public MapPoint ToWorld(MapPoint uv)
            => new MapPoint(centerX - halfExtent + uv.x * Size, centerZ - halfExtent + uv.z * Size);

        /// <summary>
        /// Position of <paramref name="world"/> on a north-up minimap centred on <paramref name="viewer"/> that shows
        /// <paramref name="viewRadius"/> metres to its edge: returns -1..1 per axis (x east, z north) and false when
        /// the point is outside the circle, in which case <paramref name="local"/> is pinned to the edge (for arrows).
        /// </summary>
        public static bool ToView(MapPoint world, MapPoint viewer, float viewRadius, float edge, out MapPoint local)
        {
            MapPoint d = (world - viewer) * (1f / Math.Max(0.01f, viewRadius));
            float len = d.Length;
            if (len <= edge)
            {
                local = d;
                return true;
            }
            local = d * (edge / len);
            return false;
        }
    }
}
