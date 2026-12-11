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
    /// T-042: builds the Vietnamese costume characters (võ sĩ áo giao lĩnh, nữ hiệp áo tứ thân) as prefabs.
    /// Inputs: CostumeSpec assets (created with defaults if missing) + Quaternius CC0 body and hair.
    /// Outputs: costume mesh assets, LacViet_Hair material and prefabs under Assets/_Project/Prefabs/Characters.
    /// Batchmode: -executeMethod LacViet.Art.EditorTools.CostumeBuilder.BuildFromCommandLine
    /// </summary>
    public static class CostumeBuilder
    {
        public const string CostumeFolder = "Assets/_Project/Art/Characters/Costumes/";
        public const string PrefabFolder = "Assets/_Project/Prefabs/Characters/";
        public const string HairMaterial = ArtPaths.Materials + "LacViet_Hair.mat";
        public const string EvidenceFolder = "Docs/Evidence/T-045/";

        public static readonly (string id, string preset)[] Characters =
        {
            ("VN_Male_VoSi", CostumeSpec.PresetMale),
            ("VN_Female_NuHiep", CostumeSpec.PresetFemale),
            ("VN_Male_TuongQuan", CostumeSpec.PresetGeneral),
            ("VN_Female_NonLa", CostumeSpec.PresetFemaleHat),
        };

        public static string SpecPath(string id) => CostumeFolder + id + ".asset";
        public static string MeshPath(string id) => CostumeFolder + id + "_Costume.asset";
        public static string PrefabPath(string id) => PrefabFolder + id + ".prefab";

        [MenuItem("LacViet/Characters/Build Vietnamese Costumes")]
        public static void BuildAllMenu()
        {
            var built = BuildAll();
            EditorUtility.DisplayDialog("LacViet", "Built:\n" + string.Join("\n", built), "OK");
        }

        [MenuItem("LacViet/Characters/Capture Costume Preview (Docs/Evidence/T-045)")]
        public static void CaptureMenu()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) CapturePreview();
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                foreach (string p in BuildAll()) Debug.Log("[LacViet.Art] Costume prefab: " + p);
                CapturePreview();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static List<string> BuildAll()
        {
            ArtSetup.EnsureFolder(CostumeFolder);
            ArtSetup.EnsureFolder(PrefabFolder);
            Material costumeMat = CostumeMaterial();
            Material hairMat = ArtSetup.GetOrCreateMaterial(HairMaterial, Shader.Find(ArtPaths.LitShader) ?? Shader.Find("Universal Render Pipeline/Lit"));
            var built = new List<string>();
            foreach (var (id, preset) in Characters)
            {
                CostumeSpec spec = GetOrCreateSpec(id, preset);
                hairMat.SetColor("_BaseColor", spec.hairColor);
                EditorUtility.SetDirty(hairMat);
                built.Add(BuildCharacter(id, spec, costumeMat, hairMat));
            }
            AssetDatabase.SaveAssets();
            return built;
        }

        public static CostumeSpec GetOrCreateSpec(string id, string preset)
        {
            var spec = AssetDatabase.LoadAssetAtPath<CostumeSpec>(SpecPath(id));
            if (spec != null) return spec;
            spec = ScriptableObject.CreateInstance<CostumeSpec>();
            spec.ApplyPreset(preset);
            AssetDatabase.CreateAsset(spec, SpecPath(id));
            return spec;
        }

        /// <summary>The palette material (one shared draw-call material); created if the art setup has not run yet.</summary>
        public static Material CostumeMaterial()
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.PaletteMaterial);
            if (m != null) return m;
            m = ArtSetup.GetOrCreateMaterial(ArtPaths.PaletteMaterial, Shader.Find(ArtPaths.LitShader));
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtPaths.PaletteTexture));
            return m;
        }

        public static SkinnedMeshRenderer FindBody(GameObject model) =>
            model.GetComponentsInChildren<SkinnedMeshRenderer>(true)
                 .Where(r => r.sharedMesh != null)
                 .OrderByDescending(r => r.sharedMesh.vertexCount)
                 .FirstOrDefault();

        /// <summary>Runs the generator for a spec against its body model (no assets written).</summary>
        public static CostumeMeshGenerator.Result Generate(CostumeSpec spec)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.CharacterModels + spec.bodyModel);
            if (model == null) throw new FileNotFoundException("[LacViet.Art] Body model not found: " + spec.bodyModel);
            SkinnedMeshRenderer body = FindBody(model);
            if (body == null) throw new System.InvalidOperationException("[LacViet.Art] No skinned body in " + spec.bodyModel);
            string[] names = body.bones.Select(b => b != null ? b.name : "").ToArray();
            return new CostumeMeshGenerator(body.sharedMesh, names, spec).Build();
        }

        private static string BuildCharacter(string id, CostumeSpec spec, Material costumeMat, Material hairMat)
        {
            CostumeMeshGenerator.Result res = Generate(spec);
            Mesh mesh = SaveMesh(res.Mesh, MeshPath(id));

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.CharacterModels + spec.bodyModel);
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                inst.name = id;
                SkinnedMeshRenderer body = FindBody(inst);
                AddSkinned(inst, body, "Costume", mesh, body.bones, body.rootBone, costumeMat);
                if (!string.IsNullOrEmpty(spec.hairModel)) AddHair(inst, body, spec, hairMat);
                string path = PrefabPath(id);
                PrefabUtility.SaveAsPrefabAsset(inst, path);
                return path;
            }
            finally
            {
                Object.DestroyImmediate(inst);
            }
        }

        /// <summary>Writes the mesh in place (keeps the asset GUID so prefabs keep their reference).</summary>
        private static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, path);
                return mesh;
            }
            string name = existing.name;
            EditorUtility.CopySerialized(mesh, existing);
            existing.name = name;
            Object.DestroyImmediate(mesh);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        private static SkinnedMeshRenderer AddSkinned(GameObject root, SkinnedMeshRenderer body, string name, Mesh mesh,
                                                      Transform[] bones, Transform rootBone, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(body.transform.parent, false);
            go.transform.localPosition = body.transform.localPosition;
            go.transform.localRotation = body.transform.localRotation;
            go.transform.localScale = body.transform.localScale;
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            smr.rootBone = rootBone;
            smr.sharedMaterial = mat;
            smr.updateWhenOffscreen = false;
            smr.localBounds = mesh.bounds;
            smr.shadowCastingMode = ShadowCastingMode.On;
            return smr;
        }

        private static void AddHair(GameObject inst, SkinnedMeshRenderer body, CostumeSpec spec, Material hairMat)
        {
            var hairModel = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.Hairstyles + spec.hairModel);
            if (hairModel == null) { Debug.LogWarning("[LacViet.Art] Hair model not found: " + spec.hairModel); return; }
            var byName = new Dictionary<string, Transform>();
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true)) byName[t.name] = t;
            foreach (SkinnedMeshRenderer hair in hairModel.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (hair.sharedMesh == null) continue;
                // Quaternius hair shares the base skeleton: rebind its bones to the body's bones by name.
                var bones = new Transform[hair.bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    string n = hair.bones[i] != null ? hair.bones[i].name : "";
                    if (!byName.TryGetValue(n, out bones[i])) bones[i] = byName.TryGetValue("Head", out var head) ? head : body.rootBone;
                }
                Transform rootBone = hair.rootBone != null && byName.TryGetValue(hair.rootBone.name, out var rb) ? rb : body.rootBone;
                AddSkinned(inst, body, "Hair_" + hair.name, hair.sharedMesh, bones, rootBone, hairMat);
            }
        }

        // ------------------------------------------------------------------ evidence
        /// <summary>Renders both prefabs (idle pose) from the front and back into Docs/Evidence/T-042.</summary>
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
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.GroundMaterial);
            if (groundMat != null) ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var idle = FindClip("Idle_Loop");
            if (idle != null) AnimationMode.StartAnimationMode();
            // Each character sits under its own slot: sampling a humanoid clip writes the character root's
            // transform (root motion), so position and facing are set on the slot instead.
            var placed = new List<GameObject>();
            var slots = new List<Transform>();
            float x = -0.55f * (Characters.Length - 1);
            foreach (var (id, _) in Characters)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(id));
                if (prefab == null) continue;
                var slot = new GameObject("Slot_" + id).transform;
                slot.position = new Vector3(x, 0f, 0f);
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, slot);
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                placed.Add(go);
                slots.Add(slot);
                x += 1.1f;
            }

            var camGo = new GameObject("Camera");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.88f, 0.91f);
            cam.fieldOfView = 32f;

            // All characters must be sampled inside ONE Begin/EndSampling block: a new block reverts earlier samples.
            void Pose()
            {
                if (idle == null) return;
                AnimationMode.BeginSampling();
                foreach (var go in placed) AnimationMode.SampleAnimationClip(go, idle, 0.5f);
                AnimationMode.EndSampling();
            }

            // Horizontal centre of the posed characters, so the camera frames them whatever the mesh pivots are.
            float CentreX()
            {
                var rs = placed.SelectMany(g => g.GetComponentsInChildren<Renderer>()).ToList();
                if (rs.Count == 0) return 0f;
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                return b.center.x;
            }

            void Shot(string file, float yaw, Vector3 camPos, Vector3 look)
            {
                foreach (var slot in slots) slot.rotation = Quaternion.Euler(0f, yaw, 0f);
                Pose();
                float cx = CentreX();
                cam.transform.position = camPos + new Vector3(cx, 0f, 0f);
                cam.transform.LookAt(look + new Vector3(cx, 0f, 0f));
                Save(cam, EvidenceFolder + file, 1280, 720);
            }

            // Quaternius models face +Z after the M1 setup rotates them 180°; the camera sits on +Z looking back.
            Shot("unity_costumes_front.png", 180f, new Vector3(0f, 1.3f, 6.2f), new Vector3(0f, 0.95f, 0f));
            Shot("unity_costumes_back.png", 0f, new Vector3(0f, 1.3f, 6.2f), new Vector3(0f, 0.95f, 0f));
            Shot("unity_costumes_close.png", 180f, new Vector3(0f, 1.65f, 3.6f), new Vector3(0f, 1.4f, 0f));
            if (idle != null) AnimationMode.StopAnimationMode();
        }

        // Exact-name match: a suffix match would pick "Crouch_Idle_Loop" before "Idle_Loop".
        private static AnimationClip FindClip(string name) => ArtShowcaseBuilder.FindClip(name);

        private static void Save(Camera cam, string path, int w, int h)
        {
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
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Debug.Log("[LacViet.Art] Saved " + path);
        }
    }
}
