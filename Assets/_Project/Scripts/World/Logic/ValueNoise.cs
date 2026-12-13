using System;

namespace LacViet.World
{
    /// <summary>
    /// Deterministic 2D value noise and fractal sum. Integer hashing only (no UnityEngine.Mathf.PerlinNoise),
    /// so the same seed gives the same island in the Editor, on device and on a future server.
    /// </summary>
    public static class ValueNoise
    {
        private static uint Hash(int x, int z, int seed)
        {
            unchecked
            {
                uint h = (uint)seed * 0x9E3779B1u;
                h ^= (uint)x * 0x85EBCA6Bu;
                h = (h << 13) | (h >> 19);
                h ^= (uint)z * 0xC2B2AE35u;
                h *= 0x27D4EB2Fu;
                h ^= h >> 15;
                h *= 0x165667B1u;
                h ^= h >> 13;
                return h;
            }
        }

        /// <summary>Random value in [-1, 1] for an integer lattice point.</summary>
        public static float Lattice(int x, int z, int seed) => (Hash(x, z, seed) & 0xFFFFFF) / 8388607.5f - 1f;

        /// <summary>Smoothly interpolated value noise in [-1, 1].</summary>
        public static float Sample(float x, float z, int seed)
        {
            int x0 = (int)Math.Floor(x), z0 = (int)Math.Floor(z);
            float fx = x - x0, fz = z - z0;
            float ux = fx * fx * (3f - 2f * fx), uz = fz * fz * (3f - 2f * fz);
            float a = Lattice(x0, z0, seed), b = Lattice(x0 + 1, z0, seed);
            float c = Lattice(x0, z0 + 1, seed), d = Lattice(x0 + 1, z0 + 1, seed);
            float ab = a + (b - a) * ux, cd = c + (d - c) * ux;
            return ab + (cd - ab) * uz;
        }

        /// <summary>Fractal sum of octaves, normalised back to about [-1, 1].</summary>
        public static float Fbm(float x, float z, int seed, int octaves = 4, float lacunarity = 2.03f, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, norm = 0f, f = 1f;
            for (int i = 0; i < octaves; i++)
            {
                sum += Sample(x * f, z * f, seed + i * 1013) * amp;
                norm += amp;
                amp *= gain;
                f *= lacunarity;
            }
            return sum / norm;
        }
    }
}
