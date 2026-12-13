using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// T-046: builds the wild beasts as in-house low-poly prefabs (no third-party models):
    /// hổ (tiger), rắn (snake), trâu rừng (wild buffalo), khỉ (monkey) and the boss Thuồng Luồng (Hạ Long water serpent).
    /// Each beast = bone hierarchy + one skinned mesh (palette material, 1 draw call) + <see cref="BeastRig"/>
    /// for procedural gait, attack and death. Sizes are in metres; beasts face +Z.
    /// Batchmode: -executeMethod LacViet.Art.EditorTools.BeastBuilder.BuildFromCommandLine
    /// </summary>
    public static class BeastBuilder
    {
        public const string MeshFolder = "Assets/_Project/Art/Beasts/";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Beasts/";
        public const string EvidenceFolder = "Docs/Evidence/T-046/";

        /// <summary>Prefab id → builder, with the triangle budget each must stay under.</summary>
        public static readonly (string id, int maxTriangles, Action<Rig> build)[] Beasts =
        {
            ("Beast_Ho", 3000, BuildTiger),
            ("Beast_TrauRung", 3000, BuildBuffalo),
            ("Beast_Khi", 2500, BuildMonkey),
            ("Beast_Ran", 2500, BuildSnake),
            ("Boss_ThuongLuong", 6000, BuildSeaSerpent),
        };

        public static string PrefabPath(string id) => PrefabFolder + id + ".prefab";
        public static string MeshPath(string id) => MeshFolder + id + "_Mesh.asset";

        [MenuItem("LacViet/Beasts/Build Beasts")]
        public static void BuildMenu()
        {
            var built = BuildAll();
            EditorUtility.DisplayDialog("LacViet", "Built:\n" + string.Join("\n", built), "OK");
        }

        [MenuItem("LacViet/Beasts/Capture Beast Preview (Docs/Evidence/T-046)")]
        public static void CaptureMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) CapturePreview();
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                foreach (string p in BuildAll()) Debug.Log("[LacViet.Art] Beast prefab: " + p);
                CapturePreview();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static List<string> BuildAll()
        {
            ArtSetup.EnsureFolder(MeshFolder);
            ArtSetup.EnsureFolder(PrefabFolder);
            Material mat = CostumeBuilder.CostumeMaterial();
            var built = new List<string>();
            foreach (var (id, _, build) in Beasts)
            {
                GameObject go = Create(id, build, out Mesh mesh);
                try
                {
                    mesh = SaveMesh(mesh, MeshPath(id));
                    go.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh = mesh;
                    go.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial = mat;
                    PrefabUtility.SaveAsPrefabAsset(go, PrefabPath(id));
                    built.Add(PrefabPath(id));
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
            AssetDatabase.SaveAssets();
            return built;
        }

        /// <summary>Builds a beast in the open scene (not saved). Caller destroys the object and the mesh.</summary>
        public static GameObject Create(string id, Action<Rig> build, out Mesh mesh)
        {
            var rig = new Rig(id);
            build(rig);
            mesh = rig.Finish();
            return rig.Root;
        }

        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            string name = existing.name;
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            UnityEngine.Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        // ================================================================== rig helper
        public sealed class Rig
        {
            public readonly GameObject Root;
            public readonly BeastRig Beast;
            public readonly LowPolyMeshBuilder Builder = new LowPolyMeshBuilder();
            private readonly Transform skeleton;
            private readonly SkinnedMeshRenderer smr;
            private readonly List<Transform> bones = new List<Transform>();

            public Rig(string name)
            {
                Root = new GameObject(name);
                skeleton = new GameObject("Skeleton").transform;
                skeleton.SetParent(Root.transform, false);
                var meshGo = new GameObject("Mesh");
                meshGo.transform.SetParent(Root.transform, false);
                smr = meshGo.AddComponent<SkinnedMeshRenderer>();
                smr.shadowCastingMode = ShadowCastingMode.On;
                smr.updateWhenOffscreen = false;
                Beast = Root.AddComponent<BeastRig>();
            }

            public Transform Bone(string name, Transform parent, Vector3 localPos)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent != null ? parent : skeleton, false);
                t.localPosition = localPos;
                bones.Add(t);
                return t;
            }

            /// <summary>Primitive-local → mesh space for a primitive placed at <paramref name="offset"/> on a bone.</summary>
            public Matrix4x4 At(Transform bone, Vector3 offset, Vector3 euler = default) =>
                smr.transform.worldToLocalMatrix * bone.localToWorldMatrix * Matrix4x4.TRS(offset, Quaternion.Euler(euler), Vector3.one);

            public int Index(Transform bone) => bones.IndexOf(bone);

            public void Ellipsoid(Transform bone, Vector3 offset, Vector3 radii, Func<Vector3, string> color, int lat = 6, int lon = 10, Vector3 euler = default) =>
                Builder.Ellipsoid(At(bone, offset, euler), radii, lat, lon, color, Index(bone));

            public void Ellipsoid(Transform bone, Vector3 offset, Vector3 radii, string color, int lat = 6, int lon = 10, Vector3 euler = default) =>
                Ellipsoid(bone, offset, radii, _ => color, lat, lon, euler);

            public void Tube(Transform bone, Vector3 from, Vector3 to, float r0, float r1, string color, int sides = 7) =>
                Builder.Tube(At(bone, Vector3.zero), from, to, r0, r1, sides, _ => color, Index(bone));

            public void Chain(Transform bone, Vector3[] pts, float[] radii, string color, int sides = 6) =>
                Builder.Chain(At(bone, Vector3.zero), pts, radii, sides, _ => color, Index(bone));

            public void Fin(Transform bone, Vector3 a, Vector3 b, Vector3 c, string color) =>
                Builder.Fin(At(bone, Vector3.zero), a, b, c, color, Index(bone));

            /// <summary>One body from rump to chest, skinned to both bones so it bends without a waist.</summary>
            public void Trunk(Transform hips, Transform chest, Vector3 centre, Vector3 radii, Func<Vector3, string> color, int lat = 14, int lon = 14)
            {
                int a = Index(hips), b = Index(chest);
                float zc = chest.localPosition.z;
                Builder.BlendedEllipsoid(At(hips, centre), radii, lat, lon, color,
                    p => LowPolyMeshBuilder.Blend(a, b, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(zc * 0.25f, zc * 0.75f, centre.z + p.z))));
            }

            public Mesh Finish()
            {
                var bind = new Matrix4x4[bones.Count];
                for (int i = 0; i < bones.Count; i++) bind[i] = bones[i].worldToLocalMatrix * smr.transform.localToWorldMatrix;
                Mesh m = Builder.ToMesh(Root.name + "_Mesh", bind);
                smr.bones = bones.ToArray();
                smr.rootBone = bones[0];
                smr.sharedMesh = m;
                Bounds b = m.bounds;
                b.Expand(b.size.magnitude * 0.3f); // room for the procedural pose
                smr.localBounds = new Bounds(bones[0].InverseTransformPoint(smr.transform.TransformPoint(b.center)), b.size);
                Beast.Init();
                return m;
            }
        }

        // ================================================================== shared pieces
        private static Func<Vector3, string> Striped(Vector3 radii, string fur, string stripe, string belly, float freq, float width)
        {
            return p =>
            {
                if (p.y < -0.5f * radii.y) return belly;
                float band = Mathf.Repeat(p.z * freq + Mathf.Abs(p.x) * 1.2f, 1f);
                return band < width && p.y > -0.35f * radii.y ? stripe : fur;
            };
        }

        /// <summary>Four two-part legs with paws/hooves; returns (upper, lower) arrays FL, FR, BL, BR.</summary>
        private static void Legs(Rig r, Transform front, Transform back, Vector3 frontAt, Vector3 backAt,
                                 float upper, float lower, float r0, float r1, string fur, string foot, bool hooves,
                                 float frontScale = 1f)
        {
            var ups = new Transform[4];
            var lows = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                bool isFront = i < 2;
                float sx = i % 2 == 0 ? -1f : 1f; // left = -X
                Vector3 at = isFront ? frontAt : backAt;
                float s = isFront ? frontScale : 1f;
                Transform up = r.Bone((isFront ? "Front" : "Back") + (sx < 0 ? "L" : "R") + "_Upper", isFront ? front : back, new Vector3(sx * at.x, at.y, at.z));
                Transform low = r.Bone((isFront ? "Front" : "Back") + (sx < 0 ? "L" : "R") + "_Lower", up, new Vector3(0f, -upper * s, 0f));
                r.Tube(up, new Vector3(0f, 0.04f, 0f), new Vector3(0f, -upper * s, 0f), r0, r0 * 0.78f, fur);
                r.Tube(low, Vector3.zero, new Vector3(0f, -lower * s, 0f), r0 * 0.72f, r1, fur);
                if (hooves) r.Tube(low, new Vector3(0f, -lower * s, 0f), new Vector3(0f, -lower * s - r1 * 1.4f, 0.01f), r1 * 1.1f, r1 * 1.25f, foot, 6);
                else r.Ellipsoid(low, new Vector3(0f, -lower * s - r1 * 0.3f, r1 * 0.5f), new Vector3(r1 * 1.25f, r1 * 0.7f, r1 * 1.5f), foot, 4, 8);
                ups[i] = up; lows[i] = low;
            }
            r.Beast.legUpper = ups;
            r.Beast.legLower = lows;
        }

        private static Transform[] Tail(Rig r, Transform parent, Vector3 start, Vector3 step, int count, float r0, float r1,
                                        Func<int, string> color, Vector3 curl = default)
        {
            var segs = new Transform[count];
            Transform prev = parent;
            Vector3 at = start;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = step + curl * i;
                segs[i] = r.Bone("Tail" + i, prev, at);
                float ra = Mathf.Lerp(r0, r1, (float)i / count), rb = Mathf.Lerp(r0, r1, (float)(i + 1) / count);
                r.Tube(segs[i], Vector3.zero, d, ra, rb, color(i), 6);
                prev = segs[i];
                at = d;
            }
            return segs;
        }

        private static void Eyes(Rig r, Transform head, float x, float y, float z, float size)
        {
            foreach (float s in new[] { -1f, 1f })
            {
                r.Ellipsoid(head, new Vector3(s * x, y, z), new Vector3(size * 0.7f, size, size * 0.5f), "eye_yellow", 3, 6);
                r.Ellipsoid(head, new Vector3(s * (x + size * 0.12f), y, z + size * 0.35f), new Vector3(size * 0.25f, size * 0.7f, size * 0.25f), "charcoal", 3, 5);
            }
        }

        // ================================================================== species
        /// <summary>Hổ: 2.3 m with tail, 0.85 m at the shoulder; orange with black stripes, white belly and muzzle.</summary>
        public static void BuildTiger(Rig r)
        {
            Transform hips = r.Bone("Hips", null, new Vector3(0f, 0.8f, -0.4f));
            Transform chest = r.Bone("Chest", hips, new Vector3(0f, 0.03f, 0.78f));
            Transform head = r.Bone("Head", chest, new Vector3(0f, 0.2f, 0.45f));
            Transform jaw = r.Bone("Jaw", head, new Vector3(0f, -0.07f, 0.06f));

            var trunkR = new Vector3(0.27f, 0.3f, 0.86f);
            r.Trunk(hips, chest, new Vector3(0f, 0.015f, 0.36f), trunkR, Striped(trunkR, "fur_orange", "charcoal", "fur_white", 3.2f, 0.3f), 16, 14);
            r.Ellipsoid(chest, new Vector3(0f, 0.11f, 0.3f), new Vector3(0.17f, 0.18f, 0.22f), p => p.y < -0.05f ? "fur_white" : "fur_orange", 5, 10, new Vector3(-25f, 0f, 0f));

            r.Ellipsoid(head, new Vector3(0f, 0.02f, 0.04f), new Vector3(0.19f, 0.17f, 0.18f),
                p => p.y > 0.08f && Mathf.Repeat(p.x * 9f, 1f) < 0.3f ? "charcoal" : (p.y < -0.06f ? "fur_white" : "fur_orange"), 6, 10);
            r.Ellipsoid(head, new Vector3(0f, -0.04f, 0.17f), new Vector3(0.115f, 0.085f, 0.11f), "fur_white", 4, 8);
            r.Ellipsoid(head, new Vector3(0f, 0f, 0.27f), new Vector3(0.04f, 0.028f, 0.025f), "charcoal", 3, 6);
            Eyes(r, head, 0.1f, 0.07f, 0.19f, 0.028f);
            foreach (float s in new[] { -1f, 1f })
            {
                r.Fin(head, new Vector3(s * 0.08f, 0.14f, -0.02f), new Vector3(s * 0.17f, 0.13f, -0.03f), new Vector3(s * 0.14f, 0.25f, -0.05f), "fur_orange");
                r.Fin(head, new Vector3(s * 0.1f, 0.15f, -0.015f), new Vector3(s * 0.15f, 0.145f, -0.02f), new Vector3(s * 0.135f, 0.21f, -0.03f), "fur_white");
            }
            r.Ellipsoid(jaw, new Vector3(0f, -0.02f, 0.12f), new Vector3(0.085f, 0.04f, 0.1f), "fur_white", 4, 8);
            foreach (float s in new[] { -1f, 1f }) // fangs
                r.Tube(head, new Vector3(s * 0.04f, -0.07f, 0.24f), new Vector3(s * 0.038f, -0.12f, 0.245f), 0.012f, 0f, "horn_ivory", 4);

            Legs(r, chest, hips, new Vector3(0.16f, -0.1f, 0.1f), new Vector3(0.15f, -0.04f, -0.2f), 0.38f, 0.34f, 0.095f, 0.06f, "fur_orange", "fur_white", false);
            r.Beast.tail = Tail(r, hips, new Vector3(0f, 0.1f, -0.46f), new Vector3(0f, -0.04f, -0.17f), 6, 0.05f, 0.035f,
                                i => i >= 4 || i % 2 == 1 ? "charcoal" : "fur_orange", new Vector3(0f, 0.012f, 0f));
            Configure(r, BeastRig.Kind.Quadruped, hips, chest, head, jaw, stride: 1.6f, maxSpeed: 9f, swing: 32f, bend: 45f, bob: 0.035f);
        }

        /// <summary>Trâu rừng: heavy grey-black wild buffalo with wide swept horns (1.6 m at the shoulder).</summary>
        public static void BuildBuffalo(Rig r)
        {
            Transform hips = r.Bone("Hips", null, new Vector3(0f, 1.05f, -0.6f));
            Transform chest = r.Bone("Chest", hips, new Vector3(0f, 0.08f, 1.05f));
            Transform head = r.Bone("Head", chest, new Vector3(0f, -0.02f, 0.62f));
            Transform jaw = r.Bone("Jaw", head, new Vector3(0f, -0.12f, 0.1f));

            r.Trunk(hips, chest, new Vector3(0f, 0.04f, 0.48f), new Vector3(0.47f, 0.5f, 1.12f), p => p.y > 0.28f ? "charcoal" : "hide_grey", 14, 14);
            // barrel between rump and chest so the body reads as one trunk, not two balls with a waist
            r.Ellipsoid(chest, new Vector3(0f, 0.32f, -0.05f), new Vector3(0.3f, 0.2f, 0.4f), "charcoal", 4, 8); // shoulder hump
            r.Ellipsoid(chest, new Vector3(0f, 0f, 0.42f), new Vector3(0.28f, 0.32f, 0.3f), "hide_grey", 5, 10);

            r.Ellipsoid(head, new Vector3(0f, 0f, 0.12f), new Vector3(0.2f, 0.22f, 0.3f), "hide_grey", 6, 10, new Vector3(30f, 0f, 0f));
            r.Ellipsoid(head, new Vector3(0f, -0.15f, 0.34f), new Vector3(0.15f, 0.12f, 0.13f), "charcoal", 4, 8);
            Eyes(r, head, 0.19f, 0.06f, 0.18f, 0.03f);
            foreach (float s in new[] { -1f, 1f })
            {
                r.Chain(head, new[]
                {
                    new Vector3(s * 0.12f, 0.16f, 0.02f), new Vector3(s * 0.42f, 0.22f, -0.05f), new Vector3(s * 0.7f, 0.36f, -0.18f),
                    new Vector3(s * 0.8f, 0.58f, -0.36f), new Vector3(s * 0.72f, 0.74f, -0.52f),
                }, new[] { 0.09f, 0.08f, 0.06f, 0.035f, 0.006f }, "horn_ivory", 7);
                r.Fin(head, new Vector3(s * 0.17f, 0.08f, -0.02f), new Vector3(s * 0.32f, 0.02f, -0.05f), new Vector3(s * 0.2f, -0.02f, 0f), "hide_grey");
            }
            r.Ellipsoid(jaw, new Vector3(0f, -0.04f, 0.2f), new Vector3(0.12f, 0.05f, 0.12f), "charcoal", 4, 8);

            Legs(r, chest, hips, new Vector3(0.26f, -0.18f, 0.12f), new Vector3(0.25f, -0.1f, -0.28f), 0.42f, 0.42f, 0.13f, 0.08f, "hide_grey", "charcoal", true);
            r.Beast.tail = Tail(r, hips, new Vector3(0f, 0.2f, -0.65f), new Vector3(0f, -0.15f, -0.05f), 4, 0.035f, 0.02f, i => i == 3 ? "charcoal" : "hide_grey");
            r.Ellipsoid(r.Beast.tail[3], new Vector3(0f, -0.2f, -0.05f), new Vector3(0.05f, 0.1f, 0.05f), "charcoal", 3, 6);
            Configure(r, BeastRig.Kind.Quadruped, hips, chest, head, jaw, stride: 1.8f, maxSpeed: 7f, swing: 24f, bend: 32f, bob: 0.04f);
        }

        /// <summary>Khỉ: small brown macaque, long arms, pale face, curled tail.</summary>
        public static void BuildMonkey(Rig r)
        {
            Transform hips = r.Bone("Hips", null, new Vector3(0f, 0.36f, -0.12f));
            Transform chest = r.Bone("Chest", hips, new Vector3(0f, 0.1f, 0.3f));
            Transform head = r.Bone("Head", chest, new Vector3(0f, 0.16f, 0.17f));
            Transform jaw = r.Bone("Jaw", head, new Vector3(0f, -0.04f, 0.06f));

            r.Trunk(hips, chest, new Vector3(0f, 0.05f, 0.15f), new Vector3(0.125f, 0.13f, 0.32f), p => p.y < -0.07f ? "fur_white" : "fur_brown", 10, 12);
            r.Ellipsoid(head, Vector3.zero, new Vector3(0.1f, 0.1f, 0.1f), "fur_brown", 5, 10);
            r.Ellipsoid(head, new Vector3(0f, -0.01f, 0.07f), new Vector3(0.075f, 0.07f, 0.045f), "fur_white", 4, 8);
            r.Ellipsoid(head, new Vector3(0f, -0.035f, 0.11f), new Vector3(0.04f, 0.03f, 0.03f), "wood_light", 3, 6);
            Eyes(r, head, 0.035f, 0.02f, 0.115f, 0.016f);
            foreach (float s in new[] { -1f, 1f })
                r.Ellipsoid(head, new Vector3(s * 0.1f, 0.01f, 0f), new Vector3(0.015f, 0.035f, 0.03f), "wood_light", 3, 6);
            r.Ellipsoid(jaw, new Vector3(0f, -0.01f, 0.06f), new Vector3(0.035f, 0.015f, 0.03f), "wood_light", 3, 6);

            Legs(r, chest, hips, new Vector3(0.1f, -0.06f, 0.05f), new Vector3(0.09f, -0.04f, -0.06f), 0.16f, 0.15f, 0.04f, 0.03f, "fur_brown", "wood_light", false, 1.25f);
            r.Beast.tail = Tail(r, hips, new Vector3(0f, 0.06f, -0.16f), new Vector3(0f, 0.02f, -0.11f), 6, 0.025f, 0.015f, _ => "fur_brown", new Vector3(0f, 0.03f, 0.022f));
            Configure(r, BeastRig.Kind.Quadruped, hips, chest, head, jaw, stride: 0.7f, maxSpeed: 6f, swing: 38f, bend: 50f, bob: 0.03f);
        }

        /// <summary>Rắn: 2.8 m green snake with dark saddle marks and ivory belly.</summary>
        public static void BuildSnake(Rig r)
        {
            Serpent(r, segments: 14, segLen: 0.2f, radius: 0.075f, tipRadius: 0.012f, height: 0.07f,
                    top: "scale_green", mark: "charcoal", belly: "horn_ivory", headRadii: new Vector3(0.085f, 0.05f, 0.13f));
            Configure(r, BeastRig.Kind.Serpent, r.Beast.spine[0], null, r.Beast.head, r.Beast.jaw, stride: 1.4f, maxSpeed: 4f);
            r.Beast.waveAmplitude = 13f; r.Beast.waveLength = 7f;
        }

        /// <summary>Thuồng Luồng: 18 m Hạ Long water serpent boss, jade with gold belly, fins and a Lý-style crest.</summary>
        public static void BuildSeaSerpent(Rig r)
        {
            Serpent(r, segments: 20, segLen: 0.9f, radius: 0.55f, tipRadius: 0.08f, height: 0.8f,
                    top: "scale_jade", mark: "water_deep", belly: "gold", headRadii: new Vector3(0.5f, 0.38f, 0.75f));
            Transform head = r.Beast.head;
            foreach (float s in new[] { -1f, 1f })
            {
                // swept-back horns and long whiskers (râu)
                r.Chain(head, new[] { new Vector3(s * 0.22f, 0.3f, -0.1f), new Vector3(s * 0.35f, 0.55f, -0.45f), new Vector3(s * 0.38f, 0.62f, -0.85f) },
                        new[] { 0.09f, 0.05f, 0.01f }, "horn_ivory", 5);
                r.Chain(head, new[] { new Vector3(s * 0.25f, -0.12f, 0.62f), new Vector3(s * 0.6f, -0.2f, 0.7f), new Vector3(s * 0.95f, -0.45f, 0.45f), new Vector3(s * 1.15f, -0.7f, 0.1f) },
                        new[] { 0.035f, 0.03f, 0.02f, 0.005f }, "gold", 4);
                r.Fin(head, new Vector3(s * 0.42f, 0f, -0.3f), new Vector3(s * 0.85f, 0.1f, -0.65f), new Vector3(s * 0.4f, -0.2f, -0.6f), "water_deep");
            }
            for (int i = 0; i < 4; i++) // crest on the skull
                r.Fin(head, new Vector3(0f, 0.36f - i * 0.02f, 0.25f - i * 0.25f), new Vector3(0f, 0.36f - i * 0.03f, 0.0f - i * 0.25f),
                      new Vector3(0f, 0.65f - i * 0.05f, -0.05f - i * 0.25f), "water_deep");
            Configure(r, BeastRig.Kind.Serpent, r.Beast.spine[0], null, head, r.Beast.jaw, stride: 6f, maxSpeed: 8f);
            r.Beast.waveAmplitude = 9f; r.Beast.waveLength = 9f; r.Beast.humpAmplitude = 6f; r.Beast.idleRate = 0.8f;
            r.Beast.attackDuration = 1.2f; r.Beast.deathDuration = 2.5f;
        }

        private static void Serpent(Rig r, int segments, float segLen, float radius, float tipRadius, float height,
                                    string top, string mark, string belly, Vector3 headRadii)
        {
            Transform head = r.Bone("Head", null, new Vector3(0f, height, 0f));
            Transform jaw = r.Bone("Jaw", head, new Vector3(0f, -headRadii.y * 0.45f, headRadii.z * 0.1f));
            r.Ellipsoid(head, new Vector3(0f, 0f, headRadii.z * 0.35f), headRadii, p => p.y < -0.4f * headRadii.y ? belly : top, 6, 10);
            r.Ellipsoid(jaw, new Vector3(0f, -headRadii.y * 0.15f, headRadii.z * 0.55f), new Vector3(headRadii.x * 0.8f, headRadii.y * 0.3f, headRadii.z * 0.75f), belly, 4, 8);
            Eyes(r, head, headRadii.x * 0.85f, headRadii.y * 0.45f, headRadii.z * 0.75f, headRadii.y * 0.28f);

            var spine = new Transform[segments + 1];
            spine[0] = head;
            Transform prev = head;
            Vector3 at = new Vector3(0f, 0f, -headRadii.z * 0.35f);
            for (int i = 1; i <= segments; i++)
            {
                Transform seg = r.Bone("Spine" + i, prev, at);
                float ra = Mathf.Lerp(radius, tipRadius, Mathf.Pow((float)(i - 1) / segments, 2f));
                if (height > 0.3f && i % 2 == 1 && i < segments - 2) // dorsal fins on the sea serpent
                    r.Fin(seg, new Vector3(0f, ra * 0.8f, -segLen * 0.1f), new Vector3(0f, ra * 0.8f, -segLen * 0.9f), new Vector3(0f, ra * 1.7f, -segLen * 0.75f), mark);
                spine[i] = seg;
                prev = seg;
                at = new Vector3(0f, 0f, -segLen);
            }

            // One continuous skin from the neck to the tail tip: 3 rings per segment, blended across each joint.
            const int perSeg = 3;
            float zNeck = spine[1].position.z + headRadii.z * 0.15f;
            var centres = new List<Vector3>();
            var radii = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var segOf = new List<int>();
            int total = segments * perSeg;
            for (int k = 0; k <= total; k++)
            {
                float u = (float)k / total;                                  // 0 neck → 1 tip
                float z = Mathf.Lerp(zNeck, spine[1].position.z - segments * segLen, u);
                int sIdx = Mathf.Clamp(1 + Mathf.FloorToInt((spine[1].position.z - z) / segLen), 1, segments);
                float t = (spine[sIdx].position.z - z) / segLen;              // 0 at the joint, 1 at the next joint
                int cur = r.Index(spine[sIdx]), prv = r.Index(spine[sIdx - 1]);
                BoneWeight w = t < 0.35f ? LowPolyMeshBuilder.Blend(cur, prv, 0.5f * (1f - t / 0.35f)) : LowPolyMeshBuilder.Blend(cur, cur, 0f);
                float rad = Mathf.Lerp(radius, tipRadius, u * u);
                if (k == total) rad = Mathf.Max(0.002f, tipRadius * 0.3f);
                centres.Add(new Vector3(0f, height, z));
                radii.Add(new Vector2(rad, rad * 0.85f));
                weights.Add(w);
                segOf.Add(sIdx);
            }
            r.Builder.RingTube(centres, radii, weights, height > 0.3f ? 12 : 10,
                (ringIdx, angle) =>
                {
                    float c = Mathf.Cos(angle);
                    if (c < -0.45f) return belly;
                    return segOf[ringIdx] % 2 == 0 && c > 0.4f ? mark : top;
                }, false, true);
            r.Beast.spine = spine;
            r.Beast.head = head;
            r.Beast.jaw = jaw;
        }

        private static void Configure(Rig r, BeastRig.Kind kind, Transform body, Transform chest, Transform head, Transform jaw,
                                      float stride, float maxSpeed, float swing = 30f, float bend = 40f, float bob = 0.03f)
        {
            BeastRig b = r.Beast;
            b.kind = kind; b.body = body; b.chest = chest; b.head = head; b.jaw = jaw;
            b.strideLength = stride; b.maxSpeed = maxSpeed; b.legSwing = swing; b.kneeBend = bend; b.bob = bob;
        }

        // ================================================================== evidence
        /// <summary>Renders all beasts mid-stride side by side, plus the boss alone, into Docs/Evidence/T-046.</summary>
        public static void CapturePreview()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(EvidenceFolder);
            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.6f; sun.color = new Color(1f, 0.92f, 0.8f);
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(40f, 150f, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.72f, 0.85f);
            RenderSettings.ambientEquatorColor = new Color(0.55f, 0.55f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.35f, 0.3f, 0.22f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.transform.localScale = new Vector3(6f, 1f, 6f);
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.GroundMaterial);
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.88f, 0.91f);
            cam.fieldOfView = 35f;

            // small beasts in a row, side-on (facing +X), walking
            // tiger, buffalo, monkey in a row; the snake slithers side-on just behind the monkey.
            // The camera sits far enough back that the tiger's tail and the snake's head stay in frame.
            float[] xs = { -3.0f, -0.2f, 2.0f, 4.3f };
            var placed = new List<BeastRig>();
            for (int i = 0; i < 4; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(Beasts[i].id));
                if (prefab == null) continue;
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.transform.SetPositionAndRotation(new Vector3(xs[i], 0f, i == 3 ? 1.1f : 0f), Quaternion.Euler(0f, 90f, 0f));
                placed.Add(go.GetComponent<BeastRig>());
            }
            Pose(placed, 2.5f);
            cam.transform.position = new Vector3(0.4f, 1.9f, -9.2f);
            cam.transform.LookAt(new Vector3(0.4f, 0.6f, 0f));
            Save(cam, EvidenceFolder + "unity_beasts_walk.png");

            foreach (BeastRig b in placed) { b.Revive(); b.Attack(); b.SpeedOverride = 0f; for (int k = 0; k < 12; k++) b.Tick(1f / 60f); }
            Save(cam, EvidenceFolder + "unity_beasts_attack.png");
            foreach (BeastRig b in placed) UnityEngine.Object.DestroyImmediate(b.gameObject);

            var bossPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath("Boss_ThuongLuong"));
            if (bossPrefab != null)
            {
                var boss = (GameObject)PrefabUtility.InstantiatePrefab(bossPrefab);
                // three-quarter side view: head toward the right of frame, the 18 m body trailing left behind it
                boss.transform.SetPositionAndRotation(new Vector3(7f, 0f, 0f), Quaternion.Euler(0f, 70f, 0f));
                Pose(new List<BeastRig> { boss.GetComponent<BeastRig>() }, 3f);
                cam.transform.position = new Vector3(0f, 6.5f, -20f);
                cam.transform.LookAt(new Vector3(-0.5f, 0.8f, -1.5f));
                Save(cam, EvidenceFolder + "unity_boss_thuongluong.png");
            }
        }

        private static void Pose(List<BeastRig> rigs, float speed)
        {
            foreach (BeastRig b in rigs)
            {
                b.Init();
                b.SpeedOverride = speed;
                for (int k = 0; k < 40; k++) b.Tick(1f / 60f); // settle into the stride
            }
        }

        private static void Save(Camera cam, string path)
        {
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            var prev = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[LacViet.Art] Saved " + path);
        }
    }
}
