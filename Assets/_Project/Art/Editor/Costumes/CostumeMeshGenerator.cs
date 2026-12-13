using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// Builds a skinned Vietnamese costume (T-042) for a Quaternius base body, without any DCC tool:
    ///  - shell pieces (quần, áo, giày, thắt lưng) copy body triangles chosen by dominant bone, pushed out
    ///    along the normal and keeping the body's bone weights, so they deform exactly like the body;
    ///  - a flared skirt cone (vạt áo / váy) weighted pelvis → thighs;
    ///  - collar strips / yếm panel laid on the chest surface (áo giao lĩnh or áo tứ thân);
    ///  - cuff rings and stacked head-wrap bands (khăn đóng / khăn mỏ quạ) rigid to their bone.
    /// Every vertex samples one palette swatch, so the costume shares the palette material (1 draw call).
    /// The body frame (up / wearer's left / forward) and the metre scale come from bind-pose bone
    /// positions, so the generator does not depend on FBX axis conversion.
    /// </summary>
    public sealed class CostumeMeshGenerator
    {
        public sealed class Result
        {
            public Mesh Mesh;
            public readonly Dictionary<string, int> PieceTriangles = new Dictionary<string, int>();
        }

        private static readonly HashSet<string> TunicBones = new HashSet<string>
        {
            "pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r",
            "upperarm_l", "upperarm_r", "lowerarm_l", "lowerarm_r",
        };
        private static readonly HashSet<string> PantsBones = new HashSet<string> { "pelvis", "thigh_l", "thigh_r", "calf_l", "calf_r" };
        private static readonly HashSet<string> FeetBones = new HashSet<string> { "foot_l", "foot_r", "ball_l", "ball_r", "ball_leaf_l", "ball_leaf_r" };

        public static readonly string[] RequiredBones =
        {
            "root", "pelvis", "spine_01", "spine_03", "neck_01", "Head", "upperarm_l", "upperarm_r",
            "lowerarm_l", "lowerarm_r", "hand_l", "calf_l", "thigh_l", "thigh_r", "foot_l", "ball_leaf_l",
        };

        // ---- input
        private readonly CostumeSpec spec;
        private readonly Vector3[] bodyV;
        private readonly Vector3[] bodyN;
        private readonly int[] bodyT;
        private readonly BoneWeight[] bodyW;
        private readonly Matrix4x4[] bindposes;
        private readonly Dictionary<string, int> boneIndex = new Dictionary<string, int>();
        private readonly string[] dom;

        // ---- body frame
        private readonly Vector3 origin, up, right, fwd;
        private readonly float k; // metres → mesh units
        private readonly float waistH, hipH, kneeH, neckH, wristX;

        // ---- output
        private readonly List<Vector3> pos = new List<Vector3>();
        private readonly List<Vector3> nor = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<BoneWeight> bw = new List<BoneWeight>();
        private readonly Result result = new Result();

        public CostumeMeshGenerator(Mesh body, string[] boneNames, CostumeSpec spec)
        {
            if (body == null) throw new ArgumentNullException(nameof(body));
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            this.spec = spec;
            bodyV = body.vertices;
            bodyN = body.normals;
            bodyT = body.triangles;
            bodyW = body.boneWeights;
            bindposes = body.bindposes;
            if (bodyW.Length != bodyV.Length || bindposes.Length != boneNames.Length)
                throw new InvalidOperationException("[LacViet.Art] Body mesh is not skinned or bones do not match bindposes.");
            for (int i = 0; i < boneNames.Length; i++) boneIndex[boneNames[i]] = i;
            foreach (string b in RequiredBones)
                if (!boneIndex.ContainsKey(b)) throw new InvalidOperationException($"[LacViet.Art] Body is missing bone '{b}' (Quaternius UE-style skeleton expected).");

            dom = new string[bodyV.Length];
            for (int i = 0; i < bodyV.Length; i++) dom[i] = boneNames[Dominant(bodyW[i])];

            origin = BonePos("root");
            up = (BonePos("Head") - BonePos("pelvis")).normalized;
            right = (BonePos("upperarm_l") - BonePos("upperarm_r")).normalized; // toward the wearer's left
            Vector3 f = BonePos("ball_leaf_l") - BonePos("foot_l");
            fwd = (f - Vector3.Dot(f, up) * up).normalized;
            k = H(BonePos("Head")) / 1.6f;
            waistH = H(BonePos("spine_01"));
            hipH = H(BonePos("pelvis"));
            kneeH = H(BonePos("calf_l"));
            neckH = H(BonePos("neck_01"));
            wristX = Mathf.Abs(X(BonePos("hand_l")));
        }

        public Result Build()
        {
            pos.Clear(); nor.Clear(); uv.Clear(); bw.Clear(); result.PieceTriangles.Clear();

            Shell("Pants", i => PantsBones.Contains(dom[i]) && H(bodyV[i]) > 0.09f * k, 0.009f, spec.pants);
            Shell("Shoes", i => FeetBones.Contains(dom[i]) || (dom[i].StartsWith("calf", StringComparison.Ordinal) && H(bodyV[i]) < 0.12f * k), 0.006f, spec.shoes);
            Shell("Tunic", i => TunicBones.Contains(dom[i]) && H(bodyV[i]) > hipH - 0.08f * k, 0.016f, spec.cloth);
            Collar();
            Cuffs();
            Skirt();
            HeadWrap();
            if (spec.armor) Armor();
            if (spec.hat) Hat();

            var mesh = new Mesh { name = spec.name + "_Costume" };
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
            result.Mesh = mesh;
            return result;
        }

        // ------------------------------------------------------------------ frame helpers
        private Vector3 BonePos(string name) => bindposes[boneIndex[name]].inverse.GetColumn(3);
        private float H(Vector3 p) => Vector3.Dot(p - origin, up);
        private float X(Vector3 p) => Vector3.Dot(p - origin, right);
        private float F(Vector3 p) => Vector3.Dot(p - origin, fwd);
        private Vector3 Frame(float x, float h, float f) => origin + right * x + up * h + fwd * f;

        private static int Dominant(BoneWeight w)
        {
            int best = w.boneIndex0; float bw0 = w.weight0;
            if (w.weight1 > bw0) { best = w.boneIndex1; bw0 = w.weight1; }
            if (w.weight2 > bw0) { best = w.boneIndex2; bw0 = w.weight2; }
            if (w.weight3 > bw0) { best = w.boneIndex3; }
            return best;
        }

        private static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Builds a normalised BoneWeight with entries sorted by weight (Unity expects that order).</summary>
        public static BoneWeight MakeWeight(int[] idx, float[] w)
        {
            var order = new List<int> { 0, 1, 2, 3 };
            order.Sort((a, b) => w[b].CompareTo(w[a]));
            float sum = 0f;
            for (int i = 0; i < 4; i++) sum += Mathf.Max(0f, w[i]);
            if (sum <= 0f) sum = 1f;
            float W(int j) => Mathf.Max(0f, w[order[j]]) / sum;
            return new BoneWeight
            {
                boneIndex0 = idx[order[0]], weight0 = W(0),
                boneIndex1 = W(1) > 0f ? idx[order[1]] : 0, weight1 = W(1),
                boneIndex2 = W(2) > 0f ? idx[order[2]] : 0, weight2 = W(2),
                boneIndex3 = W(3) > 0f ? idx[order[3]] : 0, weight3 = W(3),
            };
        }

        private BoneWeight Rigid(string bone) => new BoneWeight { boneIndex0 = boneIndex[bone], weight0 = 1f };

        private void Count(string piece, int tris)
        {
            result.PieceTriangles.TryGetValue(piece, out int n);
            result.PieceTriangles[piece] = n + tris;
        }

        /// <summary>Emits a flat triangle wound so its face normal agrees with <paramref name="outward"/>.</summary>
        private void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward, string color, BoneWeight wa, BoneWeight wb, BoneWeight wc)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(n, outward) < 0f) { (b, c) = (c, b); (wb, wc) = (wc, wb); n = -n; }
            n.Normalize();
            Vector2 t = PaletteSwatches.UV(color);
            pos.Add(a); pos.Add(b); pos.Add(c);
            nor.Add(n); nor.Add(n); nor.Add(n);
            uv.Add(t); uv.Add(t); uv.Add(t);
            bw.Add(wa); bw.Add(wb); bw.Add(wc);
        }

        // ------------------------------------------------------------------ pieces
        private void Shell(string piece, Func<int, bool> pred, float offset, string color)
        {
            Vector2 t = PaletteSwatches.UV(color);
            int count = 0;
            for (int i = 0; i + 2 < bodyT.Length; i += 3)
            {
                int a = bodyT[i], b = bodyT[i + 1], c = bodyT[i + 2];
                if (!(pred(a) && pred(b) && pred(c))) continue;
                foreach (int v in new[] { a, b, c })
                {
                    pos.Add(bodyV[v] + bodyN[v] * (offset * k));
                    nor.Add(bodyN[v]);
                    uv.Add(t);
                    bw.Add(bodyW[v]);
                }
                count++;
            }
            Count(piece, count);
        }

        private List<int> tunicVerts;

        /// <summary>
        /// Front (or back) body surface near (x, h): returns the nearest front-most vertex (for its bone weights)
        /// and a smoothed depth (mean of the outer layer within the search radius), or -1 if no body there.
        /// </summary>
        private int Surface(float x, float h, bool back, out float depth)
        {
            if (tunicVerts == null)
            {
                tunicVerts = new List<int>();
                for (int i = 0; i < bodyV.Length; i++)
                    if (TunicBones.Contains(dom[i]) || dom[i] == "neck_01") tunicVerts.Add(i);
            }
            float r2 = 0.03f * k * (0.03f * k), best = float.MinValue; int bi = -1;
            float sgn = back ? -1f : 1f;
            foreach (int i in tunicVerts)
            {
                Vector3 p = bodyV[i];
                float dx = X(p) - x, dh = H(p) - h;
                if (dx * dx + dh * dh >= r2) continue;
                float f = sgn * F(p);
                if (f > best) { best = f; bi = i; }
            }
            depth = 0f;
            if (bi < 0) return -1;
            // average the outer layer (within 1.5 cm of the front-most) so overlays do not follow single spikes
            float sum = 0f; int n = 0;
            foreach (int i in tunicVerts)
            {
                Vector3 p = bodyV[i];
                float dx = X(p) - x, dh = H(p) - h;
                if (dx * dx + dh * dh >= r2) continue;
                float f = sgn * F(p);
                if (f > best - 0.015f * k) { sum += f; n++; }
            }
            depth = sgn * Mathf.Max(sum / n, best - 0.004f * k);
            return bi;
        }

        private struct SurfacePoint { public Vector3 P; public BoneWeight W; public bool Ok; }

        private SurfacePoint OnSurface(Vector2 xh, float offset, bool back = false)
        {
            int i = Surface(xh.x, xh.y, back, out float depth);
            if (i < 0) return default;
            float f = depth + (back ? -offset : offset) * k;
            return new SurfacePoint { P = Frame(xh.x, xh.y, f), W = bodyW[i], Ok = true };
        }

        /// <summary>Lays a grid between two rows of (x, h) points onto the chest surface.</summary>
        private int Overlay(List<Vector2> rowA, List<Vector2> rowB, string color, float offset)
        {
            int n = 0;
            var a = rowA.ConvertAll(p => OnSurface(p, offset));
            var b = rowB.ConvertAll(p => OnSurface(p, offset));
            for (int j = 0; j + 1 < a.Count; j++)
            {
                SurfacePoint p0 = a[j], p1 = a[j + 1], p2 = b[j + 1], p3 = b[j];
                if (!(p0.Ok && p1.Ok && p2.Ok && p3.Ok)) continue;
                Tri(p0.P, p3.P, p2.P, fwd, color, p0.W, p3.W, p2.W);
                Tri(p0.P, p2.P, p1.P, fwd, color, p0.W, p2.W, p1.W);
                n += 2;
            }
            return n;
        }

        private static void Strip(IList<Vector2> path, float width, int steps, List<Vector2> a, List<Vector2> b)
        {
            for (int s = 0; s <= steps; s++)
            {
                float t = (float)s / steps * (path.Count - 1);
                int i = Mathf.Min(path.Count - 2, Mathf.FloorToInt(t));
                float f = t - i;
                Vector2 p = Vector2.Lerp(path[i], path[i + 1], f);
                Vector2 d = (path[i + 1] - path[i]).normalized;
                Vector2 n = new Vector2(-d.y, d.x) * (width * 0.5f);
                a.Add(p + n); b.Add(p - n);
            }
        }

        private void Collar()
        {
            const float offset = 0.03f;
            int n = 0;
            if (spec.openFront)
            {
                // áo tứ thân: two front panels meet at the waist; the yếm shows between them.
                var top = new Vector2(0.075f * k, neckH - 0.015f * k);
                var bottom = new Vector2(0.045f * k, waistH + 0.02f * k);
                const int rows = 20, cols = 14;
                List<Vector2> prev = null;
                for (int s = 0; s <= rows; s++)
                {
                    float t = (float)s / rows;
                    float h = Mathf.Lerp(top.y, bottom.y, t), xl = Mathf.Lerp(top.x, bottom.x, t);
                    var row = new List<Vector2>();
                    for (int j = 0; j <= cols; j++) row.Add(new Vector2(-xl + 2f * xl * j / cols, h));
                    if (prev != null) n += Overlay(prev, row, spec.inner, offset);
                    prev = row;
                }
                foreach (float side in new[] { 1f, -1f })
                {
                    var a = new List<Vector2>(); var b = new List<Vector2>();
                    Strip(new[] { new Vector2(side * top.x, top.y), new Vector2(side * bottom.x, bottom.y) }, 0.034f * k, 10, a, b);
                    n += Overlay(a, b, spec.trim, offset + 0.002f);
                }
            }
            else
            {
                // áo giao lĩnh: collar runs round the neck then the right panel crosses to the wearer's right waist.
                var path = new[]
                {
                    new Vector2(-0.065f * k, neckH - 0.005f * k), new Vector2(0f, neckH - 0.04f * k),
                    new Vector2(0.07f * k, neckH - 0.035f * k), new Vector2(-0.13f * k, waistH - 0.01f * k),
                };
                var a = new List<Vector2>(); var b = new List<Vector2>();
                Strip(path, 0.036f * k, 24, a, b);
                n += Overlay(a, b, spec.trim, offset);
            }
            Count("Collar", n);
        }

        private void Cuffs()
        {
            int n = 0;
            foreach (string side in new[] { "l", "r" })
            {
                float sgn = side == "l" ? 1f : -1f, xc = sgn * (wristX - 0.075f * k);
                string bone = "lowerarm_" + side;
                float cy = 0f, cf = 0f; int cnt = 0;
                for (int i = 0; i < bodyV.Length; i++)
                {
                    if (dom[i] != bone || Mathf.Abs(X(bodyV[i]) - xc) > 0.01f * k) continue;
                    cy += H(bodyV[i]); cf += F(bodyV[i]); cnt++;
                }
                if (cnt == 0) continue;
                cy /= cnt; cf /= cnt;
                float rad = 0f;
                for (int i = 0; i < bodyV.Length; i++)
                {
                    if (dom[i] != bone || Mathf.Abs(X(bodyV[i]) - xc) > 0.01f * k) continue;
                    rad = Mathf.Max(rad, new Vector2(H(bodyV[i]) - cy, F(bodyV[i]) - cf).magnitude);
                }
                BoneWeight w = Rigid(bone);
                const int sides = 14;
                Vector3 P(float dx, float ang, float r) => origin + right * (xc + dx) + up * (cy + Mathf.Cos(ang) * r) + fwd * (cf + Mathf.Sin(ang) * r);
                for (int s = 0; s < sides; s++)
                {
                    float a0 = 2f * Mathf.PI * s / sides, a1 = 2f * Mathf.PI * (s + 1) / sides, am = (a0 + a1) * 0.5f;
                    Vector3 o = up * Mathf.Cos(am) + fwd * Mathf.Sin(am);
                    Vector3 q0 = P(-0.025f * k, a0, rad + 0.024f * k), q1 = P(-0.025f * k, a1, rad + 0.024f * k);
                    Vector3 q2 = P(0.025f * k, a1, rad + 0.03f * k), q3 = P(0.025f * k, a0, rad + 0.03f * k);
                    Tri(q0, q1, q2, o, spec.trim, w, w, w);
                    Tri(q0, q2, q3, o, spec.trim, w, w, w);
                    n += 2;
                }
            }
            Count("Cuffs", n);
        }

        private void Skirt()
        {
            float band = hipH - 0.05f * k, rx = 0f, rf = 0f, cf = 0f; int cnt = 0;
            for (int i = 0; i < bodyV.Length; i++)
            {
                if (!PantsBones.Contains(dom[i]) || Mathf.Abs(H(bodyV[i]) - band) > 0.02f * k) continue;
                rx = Mathf.Max(rx, Mathf.Abs(X(bodyV[i]))); cf += F(bodyV[i]); cnt++;
            }
            cf /= Mathf.Max(cnt, 1);
            for (int i = 0; i < bodyV.Length; i++)
            {
                if (!PantsBones.Contains(dom[i]) || Mathf.Abs(H(bodyV[i]) - band) > 0.02f * k) continue;
                rf = Mathf.Max(rf, Mathf.Abs(F(bodyV[i]) - cf));
            }
            rx += 0.045f * k; rf += 0.08f * k;

            float topH = waistH - 0.02f * k, hemH = spec.ankleHem ? 0.14f * k : kneeH - 0.06f * k;
            // ring 0→1 is the belt (thắt lưng), the last ring is the hem trim.
            var heights = new List<float> { topH, topH - 0.07f * k };
            const int body = 6;
            for (int r = 1; r <= body; r++) heights.Add(Mathf.Lerp(topH - 0.07f * k, hemH, (float)r / body));
            const int sides = 24;
            int pelvis = boneIndex["pelvis"], tl = boneIndex["thigh_l"], tr = boneIndex["thigh_r"];
            var ring = new Vector3[heights.Count, sides];
            var outward = new Vector3[sides];
            var weights = new BoneWeight[heights.Count, sides];
            for (int r = 0; r < heights.Count; r++)
            {
                float t = (topH - heights[r]) / (topH - hemH);
                float flare = 1f + (spec.flare - 1f) * Mathf.Pow(t, 1.3f);
                float legW = Mathf.Min(0.85f, t * 1.1f);
                for (int s = 0; s < sides; s++)
                {
                    float a = 2f * Mathf.PI * s / sides;
                    ring[r, s] = Frame(Mathf.Cos(a) * rx * flare, heights[r], cf + Mathf.Sin(a) * rf * flare);
                    outward[s] = right * Mathf.Cos(a) + fwd * Mathf.Sin(a);
                    float wl = Smoothstep(-0.5f, 0.5f, Mathf.Cos(a));
                    weights[r, s] = MakeWeight(new[] { pelvis, tl, tr, pelvis }, new[] { 1f - legW, legW * wl, legW * (1f - wl), 0f });
                }
            }
            int n = 0;
            for (int r = 0; r + 1 < heights.Count; r++)
            {
                string col = r == 0 ? spec.belt : r == heights.Count - 2 ? spec.trim : spec.skirt;
                for (int s = 0; s < sides; s++)
                {
                    int s2 = (s + 1) % sides;
                    Vector3 o = (outward[s] + outward[s2]).normalized;
                    Vector3 a = ring[r, s], b = ring[r, s2], c = ring[r + 1, s2], d = ring[r + 1, s];
                    BoneWeight wa = weights[r, s], wb = weights[r, s2], wc = weights[r + 1, s2], wd = weights[r + 1, s];
                    // outside and inside faces, so the skirt never looks hollow from a low camera
                    Tri(a, d, c, o, col, wa, wd, wc); Tri(a, c, b, o, col, wa, wc, wb);
                    if (r > 0) { Tri(a, d, c, -o, col, wa, wd, wc); Tri(a, c, b, -o, col, wa, wc, wb); n += 2; }
                    n += 2;
                }
            }
            Count("Skirt", n);
        }

        /// <summary>Giáp vảy: a leather cuirass shell, overlapping lamellar plates front and back, shoulder guards.</summary>
        private void Armor()
        {
            // Lamellar cuirass built like the skirt: a stack of closed rows fitted to the torso cross-section.
            // Every row is a band of small plates (alternating tones) whose lower edge flares out a little, so
            // rows overlap like real lamellar armour and every edge is straight. Rows are rigid to the spine
            // bone at their height.
            int n = 0;
            const int sides = 24;
            float top = neckH - 0.085f * k, bottom = waistH - 0.005f * k;
            int rows = Mathf.Max(3, Mathf.RoundToInt((top - bottom) / (0.042f * k)));
            float rowH = (top - bottom) / rows;
            for (int row = 0; row < rows; row++)
            {
                float h0 = top - row * rowH, h1 = h0 - rowH * 1.18f; // 18 % overlap with the next row
                if (!TorsoSection((h0 + h1) * 0.5f, out float cx, out float cf, out float rx, out float rFront, out float rBack)) continue;
                string bone = (h0 + h1) * 0.5f > H(BonePos("spine_03")) ? "spine_03"
                            : (h0 + h1) * 0.5f > H(BonePos("spine_02")) ? "spine_02" : "spine_01";
                BoneWeight w = Rigid(bone);
                float inT = (0.03f + row * 0.0015f) * k, outB = (0.045f + row * 0.0015f) * k;
                Vector3 P(float h, float ang, float extra)
                {
                    float c = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                    float rf = sn >= 0f ? rFront : rBack;
                    return Frame(cx + c * (rx + extra), h, cf + sn * (rf + extra));
                }
                for (int sIdx = 0; sIdx < sides; sIdx++)
                {
                    float a0 = 2f * Mathf.PI * sIdx / sides, a1 = 2f * Mathf.PI * (sIdx + 1) / sides, am = (a0 + a1) * 0.5f;
                    Vector3 o = right * Mathf.Cos(am) + fwd * Mathf.Sin(am);
                    string col = row == 0 ? spec.armorTrim : ((sIdx + row) % 2 == 0 ? spec.armorColor : spec.armorShade);
                    Vector3 A = P(h0, a0, inT), B = P(h0, a1, inT), C = P(h1, a1, outB), D = P(h1, a0, outB);
                    Tri(A, D, C, o, col, w, w, w);
                    Tri(A, C, B, o, col, w, w, w);
                    // underside lip so the flared edge does not look paper-thin from below
                    Vector3 Ci = P(h1, a1, inT), Di = P(h1, a0, inT);
                    Tri(D, Di, Ci, -up, spec.armorShade, w, w, w);
                    Tri(D, Ci, C, -up, spec.armorShade, w, w, w);
                    n += 4;
                }
            }
            // shoulder guards: three bands down each upper arm, rigid to the upper arm. They cover only the
            // top of the arm (about ±100° from the top) and sit close to it, so they read as pauldrons, not wings.
            const float guardArc = 100f * Mathf.Deg2Rad;
            foreach (string side in new[] { "l", "r" })
            {
                string bone = "upperarm_" + side;
                float sgn = side == "l" ? 1f : -1f;
                float x0 = Mathf.Abs(X(BonePos(bone)));
                for (int band = 0; band < 3; band++)
                {
                    float xa = sgn * (x0 + (0.01f + band * 0.045f) * k), xb = sgn * (x0 + (0.065f + band * 0.045f) * k);
                    if (!ArmSection(bone, xa, out float cy, out float cf, out float rad)) continue;
                    float ra = rad + (0.018f + band * 0.003f) * k, rb = rad + (0.026f + band * 0.003f) * k;
                    n += Ring(bone, xa, xb, cy, cf, ra, rb, band == 2 ? spec.armorTrim : spec.armorColor, 8, 0f, guardArc);
                }
            }
            Count("Armor", n);
        }

        /// <summary>Torso cross-section at height h: centre (x, forward) and half-extents sideways, front and back.</summary>
        private bool TorsoSection(float h, out float cx, out float cf, out float rx, out float rFront, out float rBack)
        {
            cx = cf = rx = rFront = rBack = 0f;
            float minX = float.MaxValue, maxX = float.MinValue, minF = float.MaxValue, maxF = float.MinValue;
            int cnt = 0;
            for (int i = 0; i < bodyV.Length; i++)
            {
                string d = dom[i];
                if (d != "spine_01" && d != "spine_02" && d != "spine_03" && d != "pelvis") continue;
                if (Mathf.Abs(H(bodyV[i]) - h) > 0.02f * k) continue;
                float x = X(bodyV[i]), f = F(bodyV[i]);
                minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minF = Mathf.Min(minF, f); maxF = Mathf.Max(maxF, f);
                cnt++;
            }
            if (cnt < 6) return false;
            cx = (minX + maxX) * 0.5f; rx = (maxX - minX) * 0.5f;
            cf = (minF + maxF) * 0.5f; rFront = maxF - cf; rBack = cf - minF;
            return true;
        }

        private bool ArmSection(string bone, float x, out float cy, out float cf, out float rad)
        {
            cy = cf = rad = 0f; int cnt = 0;
            for (int i = 0; i < bodyV.Length; i++)
            {
                if (dom[i] != bone || Mathf.Abs(X(bodyV[i]) - x) > 0.012f * k) continue;
                cy += H(bodyV[i]); cf += F(bodyV[i]); cnt++;
            }
            if (cnt == 0) return false;
            cy /= cnt; cf /= cnt;
            for (int i = 0; i < bodyV.Length; i++)
            {
                if (dom[i] != bone || Mathf.Abs(X(bodyV[i]) - x) > 0.012f * k) continue;
                rad = Mathf.Max(rad, new Vector2(H(bodyV[i]) - cy, F(bodyV[i]) - cf).magnitude);
            }
            return true;
        }

        /// <summary>Partial ring around the arm axis (angles from the top, round the front and back).</summary>
        private int Ring(string bone, float xa, float xb, float cy, float cf, float ra, float rb, string color, int sides, float a0, float a1)
        {
            BoneWeight w = Rigid(bone);
            Vector3 P(float x, float ang, float r) => origin + right * x + up * (cy + Mathf.Cos(ang) * r) + fwd * (cf + Mathf.Sin(ang) * r);
            int n = 0;
            foreach (float s0 in new[] { 1f, -1f }) // front half and back half, both starting at the top
                for (int s = 0; s < sides; s++)
                {
                    float t0 = s0 * Mathf.Lerp(0f, a1, (float)s / sides), t1 = s0 * Mathf.Lerp(0f, a1, (float)(s + 1) / sides);
                    float am = (t0 + t1) * 0.5f;
                    Vector3 o = up * Mathf.Cos(am) + fwd * Mathf.Sin(am);
                    Vector3 q0 = P(xa, t0, ra), q1 = P(xa, t1, ra), q2 = P(xb, t1, rb), q3 = P(xb, t0, rb);
                    Tri(q0, q1, q2, o, color, w, w, w);
                    Tri(q0, q2, q3, o, color, w, w, w);
                    n += 2;
                }
            return n;
        }

        /// <summary>Nón lá: conical leaf hat resting on the head wrap, rigid to the Head bone.</summary>
        private void Hat()
        {
            float wrapTop = spec.wrapBands.Length > 0 ? spec.wrapBands[spec.wrapBands.Length - 1].top : 0.08f;
            float baseH = H(BonePos("Head")) + (spec.wrapHeight + wrapTop * 0.55f) * k;
            Vector3 c = BonePos("Head");
            float cx = X(c), cf = F(c) - 0.01f * k;
            BoneWeight w = Rigid("Head");
            // outer and inner lathe profiles (radius, height) of a 50 cm hat, ribs alternate straw tones
            var outer = new[] { new Vector2(0.25f, 0f), new Vector2(0.19f, 0.05f), new Vector2(0.125f, 0.105f), new Vector2(0.055f, 0.16f), new Vector2(0f, 0.2f) };
            var inner = new[] { new Vector2(0.25f, -0.006f), new Vector2(0.19f, 0.042f), new Vector2(0.125f, 0.095f), new Vector2(0.055f, 0.148f), new Vector2(0f, 0.188f) };
            const int sides = 16;
            Vector3 P(Vector2 rh, float ang) => Frame(cx + Mathf.Cos(ang) * rh.x * k, baseH + rh.y * k, cf + Mathf.Sin(ang) * rh.x * k);
            Vector3 apex = Frame(cx, baseH + 0.2f * k, cf);
            int n = 0;
            for (int s = 0; s < sides; s++)
            {
                float a0 = 2f * Mathf.PI * s / sides, a1 = 2f * Mathf.PI * (s + 1) / sides, am = (a0 + a1) * 0.5f;
                Vector3 radial = right * Mathf.Cos(am) + fwd * Mathf.Sin(am);
                for (int r = 0; r + 1 < outer.Length; r++)
                {
                    string col = (s + r) % 2 == 0 ? "thatch" : "straw_dark";
                    Vector3 o = (radial * 0.8f + up).normalized;
                    Vector3 A = P(outer[r], a0), B = P(outer[r], a1), C = P(outer[r + 1], a1), D = P(outer[r + 1], a0);
                    Tri(A, B, C, o, col, w, w, w); Tri(A, C, D, o, col, w, w, w);
                    Vector3 Ai = P(inner[r], a0), Bi = P(inner[r], a1), Ci = P(inner[r + 1], a1), Di = P(inner[r + 1], a0);
                    Tri(Ai, Bi, Ci, -o, "straw_dark", w, w, w); Tri(Ai, Ci, Di, -o, "straw_dark", w, w, w);
                    n += 4;
                }
                // brim rim between outer and inner edge
                Vector3 E0 = P(outer[0], a0), E1 = P(outer[0], a1), I0 = P(inner[0], a0), I1 = P(inner[0], a1);
                Tri(E0, I0, I1, radial, "straw_dark", w, w, w); Tri(E0, I1, E1, radial, "straw_dark", w, w, w);
                n += 2;
            }
            Count("Hat", n);
        }

        private void HeadWrap()
        {
            float foreH = H(BonePos("Head")) + spec.wrapHeight * k;
            float cx = 0f, cfh = 0f; int cnt = 0;
            float tol = 0.012f * k;
            for (int pass = 0; pass < 2 && cnt == 0; pass++, tol *= 3f)
                for (int i = 0; i < bodyV.Length; i++)
                {
                    if (dom[i] != "Head" || Mathf.Abs(H(bodyV[i]) - foreH) > tol) continue;
                    cx += X(bodyV[i]); cfh += F(bodyV[i]); cnt++;
                }
            if (cnt == 0) { Count("HeadWrap", 0); return; }
            tol /= 3f;
            cx /= cnt; cfh /= cnt;
            float r = 0f;
            for (int i = 0; i < bodyV.Length; i++)
            {
                if (dom[i] != "Head" || Mathf.Abs(H(bodyV[i]) - foreH) > tol) continue;
                r = Mathf.Max(r, new Vector2(X(bodyV[i]) - cx, F(bodyV[i]) - cfh).magnitude);
            }
            r += 0.012f * k;
            BoneWeight w = Rigid("Head");
            Vector3 P(float h, float ang, float rad) => Frame(cx + Mathf.Cos(ang) * rad, h, cfh + Mathf.Sin(ang) * rad);
            Vector3 centre = Frame(cx, foreH, cfh);
            const int sides = 20;
            int n = 0;
            foreach (CostumeSpec.WrapBand band in spec.wrapBands)
            {
                for (int s = 0; s < sides; s++)
                {
                    float a0 = 2f * Mathf.PI * s / sides, a1 = 2f * Mathf.PI * (s + 1) / sides;
                    Vector3 A = P(foreH + band.bottom * k, a0, r * band.bottomScale), B = P(foreH + band.bottom * k, a1, r * band.bottomScale);
                    Vector3 C = P(foreH + band.top * k, a1, r * band.topScale), D = P(foreH + band.top * k, a0, r * band.topScale);
                    Vector3 o = ((A + B + C + D) * 0.25f - centre).normalized;
                    Tri(A, C, B, o, band.color, w, w, w);
                    Tri(A, D, C, o, band.color, w, w, w);
                    n += 2;
                }
            }
            if (spec.beak && !spec.hat && spec.wrapBands.Length > 0)
            {
                // khăn mỏ quạ: pointed fold at the front, double-sided
                float top = foreH + spec.wrapBands[spec.wrapBands.Length - 1].top * k;
                const float front = Mathf.PI / 2f;
                Vector3 L = P(top - 0.02f * k, front - 0.5f, r * 1.02f), R = P(top - 0.02f * k, front + 0.5f, r * 1.02f);
                Vector3 tip = P(top + 0.07f * k, front, r * 1.15f), bas = P(top - 0.045f * k, front, r * 1.06f);
                foreach (Vector3 o in new[] { fwd, -fwd })
                {
                    Tri(L, tip, bas, o, spec.wrapColor, w, w, w);
                    Tri(bas, tip, R, o, spec.wrapColor, w, w, w);
                    n += 2;
                }
            }
            Count("HeadWrap", n);
        }
    }
}
