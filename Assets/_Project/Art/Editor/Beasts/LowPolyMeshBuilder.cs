using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// Flat-shaded low-poly primitives (ellipsoid, tube, cone, fin) written into one skinned mesh.
    /// Each primitive is rigid to one bone and samples palette swatches, so a whole beast is one draw call.
    /// Colour callbacks receive the primitive-local position (before <c>toMesh</c>).
    /// </summary>
    public sealed class LowPolyMeshBuilder
    {
        private readonly List<Vector3> pos = new List<Vector3>();
        private readonly List<Vector3> nor = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<BoneWeight> bw = new List<BoneWeight>();

        public int TriangleCount => pos.Count / 3;

        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, string color, int bone)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, outward) < 0f) { (b, c) = (c, b); n = -n; }
            n.Normalize();
            Vector2 t = PaletteSwatches.UV(color);
            var w = new BoneWeight { boneIndex0 = bone, weight0 = 1f };
            pos.Add(a); pos.Add(b); pos.Add(c);
            nor.Add(n); nor.Add(n); nor.Add(n);
            uv.Add(t); uv.Add(t); uv.Add(t);
            bw.Add(w); bw.Add(w); bw.Add(w);
        }

        /// <summary>Ellipsoid with poles on local Z (lat rings along Z), centred at the local origin.</summary>
        public void Ellipsoid(Matrix4x4 toMesh, Vector3 radii, int lat, int lon, Func<Vector3, string> color, int bone)
        {
            var grid = new Vector3[lat + 1, lon];
            for (int i = 0; i <= lat; i++)
            {
                float th = Mathf.PI * i / lat;
                for (int j = 0; j < lon; j++)
                {
                    float ph = 2f * Mathf.PI * j / lon;
                    grid[i, j] = new Vector3(radii.x * Mathf.Sin(th) * Mathf.Cos(ph), radii.y * Mathf.Sin(th) * Mathf.Sin(ph), radii.z * Mathf.Cos(th));
                }
            }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    int j2 = (j + 1) % lon;
                    Vector3 a = grid[i, j], b = grid[i, j2], c = grid[i + 1, j2], d = grid[i + 1, j];
                    Quad(toMesh, a, b, c, d, Vector3.zero, color, bone);
                }
        }

        /// <summary>Tapered tube from <paramref name="from"/> to <paramref name="to"/> (local), capped at both ends.</summary>
        public void Tube(Matrix4x4 toMesh, Vector3 from, Vector3 to, float r0, float r1, int sides, Func<Vector3, string> color, int bone, bool caps = true)
        {
            Vector3 axis = to - from;
            if (axis.sqrMagnitude < 1e-10f) return;
            Vector3 dir = axis.normalized;
            Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
            Vector3 side2 = Vector3.Cross(dir, side);
            var ra = new Vector3[sides];
            var rb = new Vector3[sides];
            for (int s = 0; s < sides; s++)
            {
                float a = 2f * Mathf.PI * s / sides;
                Vector3 o = side * Mathf.Cos(a) + side2 * Mathf.Sin(a);
                ra[s] = from + o * r0;
                rb[s] = to + o * r1;
            }
            for (int s = 0; s < sides; s++)
            {
                int s2 = (s + 1) % sides;
                Vector3 mid = (from + to) * 0.5f;
                Quad(toMesh, ra[s], ra[s2], rb[s2], rb[s], mid, color, bone);
                if (!caps) continue;
                if (r0 > 1e-4f) TriL(toMesh, from, ra[s2], ra[s], from - dir, color, bone);
                if (r1 > 1e-4f) TriL(toMesh, to, rb[s], rb[s2], to + dir, color, bone);
            }
        }

        /// <summary>Tube along a polyline with radii per point (horns, tails, whiskers).</summary>
        public void Chain(Matrix4x4 toMesh, IList<Vector3> points, IList<float> radii, int sides, Func<Vector3, string> color, int bone)
        {
            for (int i = 0; i + 1 < points.Count; i++)
                Tube(toMesh, points[i], points[i + 1], radii[i], radii[i + 1], sides, color, bone, i == 0 || i + 2 == points.Count);
        }

        /// <summary>Flat double-sided triangle (fins, ears, crest).</summary>
        public void Fin(Matrix4x4 toMesh, Vector3 a, Vector3 b, Vector3 c, string color, int bone)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            Vector3 A = toMesh.MultiplyPoint3x4(a), B = toMesh.MultiplyPoint3x4(b), C = toMesh.MultiplyPoint3x4(c);
            Vector3 N = toMesh.MultiplyVector(n);
            Tri(A, B, C, N, color, bone);
            Tri(A, B, C, -N, color, bone);
        }

        private void Quad(Matrix4x4 m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 centre, Func<Vector3, string> color, int bone)
        {
            string col = color((a + b + c + d) * 0.25f);
            Vector3 hint = (a + b + c + d) * 0.25f - centre;
            Vector3 A = m.MultiplyPoint3x4(a), B = m.MultiplyPoint3x4(b), C = m.MultiplyPoint3x4(c), D = m.MultiplyPoint3x4(d);
            Vector3 H = m.MultiplyVector(hint);
            Tri(A, B, C, H, col, bone);
            Tri(A, C, D, H, col, bone);
        }

        private void TriL(Matrix4x4 m, Vector3 a, Vector3 b, Vector3 c, Vector3 outwardPoint, Func<Vector3, string> color, int bone)
        {
            string col = color((a + b + c) / 3f);
            Vector3 hint = outwardPoint - (a + b + c) / 3f;
            Tri(m.MultiplyPoint3x4(a), m.MultiplyPoint3x4(b), m.MultiplyPoint3x4(c), m.MultiplyVector(hint), col, bone);
        }

        public Mesh ToMesh(string name, Matrix4x4[] bindposes)
        {
            var mesh = new Mesh { name = name };
            if (pos.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(pos);
            mesh.SetNormals(nor);
            mesh.SetUVs(0, uv);
            mesh.boneWeights = bw.ToArray();
            var tris = new int[pos.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetTriangles(tris, 0);
            mesh.bindposes = bindposes;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
