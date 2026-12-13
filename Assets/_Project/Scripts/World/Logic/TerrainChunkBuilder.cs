using System;

namespace LacViet.World
{
    /// <summary>Raw mesh arrays of one terrain chunk (positions local to the chunk origin).</summary>
    public sealed class TerrainChunkData
    {
        public int ChunkX;
        public int ChunkZ;
        /// <summary>World position of the chunk's local origin (its south-west corner, y = 0).</summary>
        public float OriginX;
        public float OriginZ;
        public float[] Positions;   // xyz per vertex
        public float[] Normals;     // xyz per vertex
        public float[] Uvs;         // uv per vertex
        public int[] Indices;
        public float MinY;
        public float MaxY;

        public int VertexCount => Positions.Length / 3;
        public int TriangleCount => Indices.Length / 3;
    }

    /// <summary>
    /// Builds flat-shaded low-poly terrain chunks from <see cref="HaLongHeightField"/>: every triangle has its own
    /// three vertices with the face normal and a UV pointing at one palette swatch (one material for the whole map,
    /// SRP Batcher friendly). Neighbouring chunks sample identical corner heights, so seams are watertight.
    /// </summary>
    public sealed class TerrainChunkBuilder
    {
        private readonly HaLongHeightField _field;
        private readonly HaLongMapSettings _s;

        public TerrainChunkBuilder(HaLongHeightField field)
        {
            _field = field;
            _s = field.Settings;
        }

        public float ChunkSize => _s.chunkCells * _s.cellSize;

        /// <summary>World x/z of grid line i (0 .. CellsPerSide).</summary>
        public float GridCoord(int i) => -_s.halfSize + i * _s.cellSize;

        public TerrainChunkData Build(int chunkX, int chunkZ)
        {
            int n = _s.chunkCells;
            int gx0 = chunkX * n, gz0 = chunkZ * n;
            float ox = GridCoord(gx0), oz = GridCoord(gz0);

            var heights = new float[(n + 1) * (n + 1)];
            for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
                heights[j * (n + 1) + i] = _field.Height(GridCoord(gx0 + i), GridCoord(gz0 + j));

            int tris = n * n * 2;
            var data = new TerrainChunkData
            {
                ChunkX = chunkX, ChunkZ = chunkZ, OriginX = ox, OriginZ = oz,
                Positions = new float[tris * 9], Normals = new float[tris * 9], Uvs = new float[tris * 6],
                Indices = new int[tris * 3], MinY = float.MaxValue, MaxY = float.MinValue,
            };
            int t = 0;
            float c = _s.cellSize;
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x0 = i * c, x1 = (i + 1) * c, z0 = j * c, z1 = (j + 1) * c;
                float h00 = heights[j * (n + 1) + i], h10 = heights[j * (n + 1) + i + 1];
                float h01 = heights[(j + 1) * (n + 1) + i], h11 = heights[(j + 1) * (n + 1) + i + 1];
                // Alternate the diagonal (checkerboard) so the low-poly facets don't all point the same way.
                if (((gx0 + i) + (gz0 + j)) % 2 == 0)
                {
                    Tri(data, ref t, x0, h00, z0, x0, h01, z1, x1, h11, z1);
                    Tri(data, ref t, x0, h00, z0, x1, h11, z1, x1, h10, z0);
                }
                else
                {
                    Tri(data, ref t, x0, h00, z0, x0, h01, z1, x1, h10, z0);
                    Tri(data, ref t, x1, h10, z0, x0, h01, z1, x1, h11, z1);
                }
            }
            return data;
        }

        /// <summary>Adds one triangle; vertices must be clockwise seen from above (Unity front face).</summary>
        private void Tri(TerrainChunkData d, ref int t,
                         float ax, float ay, float az, float bx, float by, float bz, float cx, float cy, float cz)
        {
            // normal = (b - a) x (c - a), pointing up for clockwise-from-above order in Unity's left-handed space
            float ux = bx - ax, uy = by - ay, uz = bz - az;
            float vx = cx - ax, vy = cy - ay, vz = cz - az;
            float nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
            float len = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (len < 1e-9f) { nx = 0f; ny = 1f; nz = 0f; len = 1f; }
            nx /= len; ny /= len; nz /= len;
            if (ny < 0f) { nx = -nx; ny = -ny; nz = -nz; }

            float slope = (float)Math.Acos(Math.Min(1f, ny)) * MapMath.Rad2Deg;
            float mx = (ax + bx + cx) / 3f, my = (ay + by + cy) / 3f, mz = (az + bz + cz) / 3f;
            SurfaceKind kind = _field.Surface(d.OriginX + mx, my, d.OriginZ + mz, slope);
            PaletteSwatch.Uv(PaletteSwatch.ForSurface(kind), out float u, out float v);

            int vi = t * 3;
            Put(d, vi, ax, ay, az, nx, ny, nz, u, v);
            Put(d, vi + 1, bx, by, bz, nx, ny, nz, u, v);
            Put(d, vi + 2, cx, cy, cz, nx, ny, nz, u, v);
            d.Indices[vi] = vi;
            d.Indices[vi + 1] = vi + 1;
            d.Indices[vi + 2] = vi + 2;
            t++;
        }

        private static void Put(TerrainChunkData d, int i, float x, float y, float z, float nx, float ny, float nz, float u, float v)
        {
            d.Positions[i * 3] = x; d.Positions[i * 3 + 1] = y; d.Positions[i * 3 + 2] = z;
            d.Normals[i * 3] = nx; d.Normals[i * 3 + 1] = ny; d.Normals[i * 3 + 2] = nz;
            d.Uvs[i * 2] = u; d.Uvs[i * 2 + 1] = v;
            if (y < d.MinY) d.MinY = y;
            if (y > d.MaxY) d.MaxY = y;
        }
    }
}
