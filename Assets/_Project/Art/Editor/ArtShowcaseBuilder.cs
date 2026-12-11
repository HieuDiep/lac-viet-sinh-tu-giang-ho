using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace LacViet.Art.EditorTools
{
    /// <summary>
    /// Builds Assets/_Project/Scenes/Art/ArtShowcase.unity: a small Hạ Long village corner that shows the
    /// art direction (palette props, karst towers, bamboo, Quaternius foliage, two idle characters, water, sky,
    /// fog and the mobile post-processing profile). Reproducible from code, so it can be rebuilt after any art change.
    /// Menu: LacViet/Art/4. Build Art Showcase Scene
    /// </summary>
    public static class ArtShowcaseBuilder
    {
        private const float WaterLevel = -0.3f;

        [MenuItem("LacViet/Art/4. Build Art Showcase Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ArtSetup.SetupMaterials();
            if (AssetDatabase.LoadAssetAtPath<VolumeProfile>(ArtPaths.PostHigh) == null)
                ArtSetup.CreatePostProcessingProfiles(ArtPaths.PostHigh, ArtPaths.PostLow);
            Build();
        }

        public static void BuildFromCommandLine()
        {
            try
            {
                ArtSetup.SetupMaterials();
                ArtSetup.CreatePostProcessingProfiles(ArtPaths.PostHigh, ArtPaths.PostLow);
                Build();
                EditorApplication.Exit(0);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void Build()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            SetupEnvironment();
            Transform root = new GameObject("Showcase").transform;

            BuildGroundAndWater(root);
            PlaceVillage(root);
            PlaceNature(root);
            PlaceCharacters(root);
            SetupCameraAndPost();

            ArtSetup.EnsureFolder(Path.GetDirectoryName(ArtPaths.ShowcaseScene)?.Replace('\\', '/') + "/");
            EditorSceneManager.SaveScene(scene, ArtPaths.ShowcaseScene);
            Debug.Log($"[LacViet.Art] Showcase scene saved: {ArtPaths.ShowcaseScene}");
        }

        // ------------------------------------------------------------------ environment
        private static void SetupEnvironment()
        {
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.SkyMaterial);
            RenderSettings.ambientMode = AmbientMode.Trilight;          // deterministic, no bake needed
            RenderSettings.ambientSkyColor = new Color32(0x9c, 0xc3, 0xe6, 0xff);
            RenderSettings.ambientEquatorColor = new Color32(0xd8, 0xcd, 0xb0, 0xff);
            RenderSettings.ambientGroundColor = new Color32(0x6b, 0x64, 0x50, 0xff);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(0xcf, 0xd9, 0xd2, 0xff);
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 420f;

            var sunGo = new GameObject("Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(0xff, 0xe7, 0xc2, 0xff);
            sun.intensity = 1.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sunGo.transform.rotation = Quaternion.LookRotation(-new Vector3(60f, 80f, 40f).normalized);
            RenderSettings.sun = sun;
        }

        private static void BuildGroundAndWater(Transform root)
        {
            var groundMat = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.GroundMaterial);
            var sandMat = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.SandMaterial);

            // PLACEHOLDER ground blocks: real terrain arrives with the Hạ Long map (M3).
            Box(root, "Ground_Island", new Vector3(0, -0.5f, 0), new Vector3(70, 1, 50), groundMat);
            Box(root, "Ground_Beach", new Vector3(0, -0.55f, 28), new Vector3(46, 1, 8), sandMat);

            var water = new GameObject("Water");
            water.transform.SetParent(root);
            water.transform.position = new Vector3(0, WaterLevel, -60);
            water.AddComponent<MeshFilter>().sharedMesh = GetOrCreateWaterMesh();
            var mr = water.AddComponent<MeshRenderer>();
            mr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.WaterMaterial);
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static Mesh GetOrCreateWaterMesh()
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(ArtPaths.WaterMesh);
            if (mesh != null) return mesh;
            const int cells = 80;
            const float size = 400f;
            var verts = new Vector3[(cells + 1) * (cells + 1)];
            var normals = new Vector3[verts.Length];
            var uvs = new Vector2[verts.Length];
            for (int z = 0, i = 0; z <= cells; z++)
            for (int x = 0; x <= cells; x++, i++)
            {
                verts[i] = new Vector3(-size / 2 + size * x / cells, 0, -size / 2 + size * z / cells);
                normals[i] = Vector3.up;
                uvs[i] = new Vector2((float)x / cells, (float)z / cells);
            }
            var tris = new int[cells * cells * 6];
            for (int z = 0, t = 0; z < cells; z++)
            for (int x = 0; x < cells; x++)
            {
                int a = z * (cells + 1) + x;
                int b = a + cells + 1;
                tris[t++] = a; tris[t++] = b; tris[t++] = a + 1;
                tris[t++] = a + 1; tris[t++] = b; tris[t++] = b + 1;
            }
            mesh = new Mesh { name = "WaterGrid_400m", vertices = verts, normals = normals, uv = uvs, triangles = tris };
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(size, 4f, size));
            AssetDatabase.CreateAsset(mesh, ArtPaths.WaterMesh);
            return mesh;
        }

        // ------------------------------------------------------------------ content
        private static void PlaceVillage(Transform root)
        {
            var g = new GameObject("Village").transform;
            g.SetParent(root);
            Place(g, ArtPaths.Generated + "Architecture/House_NhaBaGian.obj", new Vector3(-6, 0, -6), 9f);
            Place(g, ArtPaths.Generated + "Architecture/Gate_CongLang.obj", new Vector3(10, 0, 16), -11f);
            Place(g, ArtPaths.Generated + "Architecture/Pavilion_Dinh.obj", new Vector3(14, 0, -4), 34f);
            Place(g, ArtPaths.Generated + "Props/Prop_Gieng.obj", new Vector3(4, 0, 3), 0f);
            Place(g, ArtPaths.Generated + "Props/Prop_Chum.obj", new Vector3(-1.3f, 0.4f, 0.5f), 0f);
            Place(g, ArtPaths.Generated + "Props/Prop_Chum.obj", new Vector3(-0.4f, 0.4f, 0.9f), 60f);
            Place(g, ArtPaths.Generated + "Props/Prop_NonLa.obj", new Vector3(3.2f, 0.9f, 2.2f), 30f);
            Place(g, ArtPaths.Generated + "Props/Prop_TrongDong.obj", new Vector3(14, 0.4f, -4), 17f);
        }

        private static void PlaceNature(Transform root)
        {
            var g = new GameObject("Nature").transform;
            g.SetParent(root);
            string[] bamboo = { "Bamboo_Clump_A", "Bamboo_Clump_B", "Bamboo_Clump_C" };
            Vector2[] bambooSpots =
            {
                new(-24, -14), new(-20, -20), new(-27, -6), new(-16, -22), new(-30, -18), new(-22, 2),
                new(-12, 14), new(-18, 10), new(26, 12), new(28, 2), new(24, -14),
            };
            for (int k = 0; k < bambooSpots.Length; k++)
                Place(g, ArtPaths.Generated + $"Nature/{bamboo[k % 3]}.obj",
                      new Vector3(bambooSpots[k].x, 0, bambooSpots[k].y), k * 75f);

            (string name, Vector3 pos, float rot, float scale)[] karsts =
            {
                ("Karst_Tower_B", new Vector3(-60, WaterLevel, -140), 23, 1f),
                ("Karst_Tower_A", new Vector3(30, WaterLevel, -110), 63, 1f),
                ("Karst_Tower_C", new Vector3(90, WaterLevel, -70), 115, 1f),
                ("Karst_Tower_A", new Vector3(-140, WaterLevel, -60), 155, 0.8f),
                ("Karst_Islet", new Vector3(45, WaterLevel, -45), 29, 1f),
                ("Karst_Islet", new Vector3(-40, WaterLevel, -50), 126, 1.3f),
                ("Karst_Tower_C", new Vector3(160, WaterLevel, -180), 52, 1.4f),
                ("Karst_Tower_B", new Vector3(-220, WaterLevel, -230), 137, 1.2f),
            };
            foreach (var k in karsts)
                Place(g, ArtPaths.Generated + $"Nature/{k.name}.obj", k.pos, k.rot, k.scale);

            // Quaternius CC0 foliage scattered on the island (deterministic).
            var rng = new System.Random(7);
            string kit = ArtPaths.NatureKit + "FBX/";
            (string file, int count, float minScale, float maxScale)[] scatter =
            {
                ("Grass_Common_Short", 140, 0.8f, 1.3f), ("Grass_Wispy_Tall", 60, 0.8f, 1.2f),
                ("Flower_3_Group", 25, 0.9f, 1.2f), ("Flower_4_Group", 25, 0.9f, 1.2f),
                ("Bush_Common", 18, 0.9f, 1.4f), ("Fern_1", 20, 0.9f, 1.3f), ("Plant_1_Big", 10, 0.9f, 1.2f),
                ("Rock_Medium_1", 6, 0.8f, 1.5f), ("Rock_Medium_2", 6, 0.8f, 1.5f), ("Rock_Medium_3", 6, 0.8f, 1.5f),
                ("CommonTree_2", 4, 0.9f, 1.1f), ("TwistedTree_1", 3, 0.9f, 1.1f),
            };
            foreach (var s in scatter)
            {
                for (int i = 0; i < s.count; i++)
                {
                    float x = (float)(rng.NextDouble() * 64 - 32);
                    float z = (float)(rng.NextDouble() * 44 - 22);
                    if (Mathf.Abs(x + 6) < 8 && Mathf.Abs(z + 6) < 6) continue;     // keep the house yard clear
                    if (Mathf.Abs(x - 14) < 5 && Mathf.Abs(z + 4) < 5) continue;     // pavilion
                    if (Mathf.Abs(x - 10) < 5 && Mathf.Abs(z - 16) < 3) continue;    // gate
                    float sc = Mathf.Lerp(s.minScale, s.maxScale, (float)rng.NextDouble());
                    Place(g, kit + s.file + ".fbx", new Vector3(x, 0, z), (float)rng.NextDouble() * 360f, sc);
                }
            }
        }

        private static void PlaceCharacters(Transform root)
        {
            var g = new GameObject("Characters").transform;
            g.SetParent(root);
            GameObject male = Place(g, ArtPaths.CharacterModels + "Superhero_Male_FullBody.fbx", new Vector3(1.5f, 0, 6), 200f);
            GameObject female = Place(g, ArtPaths.CharacterModels + "Superhero_Female_FullBody.fbx", new Vector3(-1.2f, 0, 6.5f), 160f);
            AssignIdle(male, "Sword_Idle", "Showcase_SwordIdle.controller");
            AssignIdle(female, "Idle_Loop", "Showcase_Idle.controller");
            AttachToHand(male, ArtPaths.Weapons + "FBX/Sword.fbx");
        }

        private static void AssignIdle(GameObject character, string clipName, string controllerFile)
        {
            if (character == null) return;
            AnimationClip clip = FindClip(clipName);
            if (clip == null) { Debug.LogWarning($"[LacViet.Art] Clip {clipName} not found."); return; }
            string dir = Path.GetDirectoryName(ArtPaths.ShowcaseAnimator)?.Replace('\\', '/') + "/";
            ArtSetup.EnsureFolder(dir);
            string path = dir + controllerFile;
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path)
                             ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(path, clip);
            var animator = character.GetComponent<Animator>();
            if (animator == null) animator = character.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
        }

        public static AnimationClip FindClip(string clipName)
        {
            foreach (string file in new[] { "UAL1_Standard.fbx", "UAL2_Standard.fbx" })
            {
                AnimationClip c = AssetDatabase.LoadAllAssetsAtPath(ArtPaths.AnimationLibrary + file)
                    .OfType<AnimationClip>()
                    .FirstOrDefault(a => a.name == clipName);
                if (c != null) return c;
            }
            return null;
        }

        private static void AttachToHand(GameObject character, string weaponPath)
        {
            if (character == null) return;
            Transform hand = character.GetComponentsInChildren<Transform>()
                .FirstOrDefault(t => t.name.ToLowerInvariant() is "hand_r" or "hand.r" or "righthand" or "mixamorig:righthand");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(weaponPath);
            if (hand == null || prefab == null)
            {
                Debug.LogWarning("[LacViet.Art] Right hand bone or sword not found; sword not attached.");
                return;
            }
            var sword = (GameObject)PrefabUtility.InstantiatePrefab(prefab, hand);
            sword.transform.localPosition = Vector3.zero;
            sword.transform.localRotation = Quaternion.identity;
        }

        private static void SetupCameraAndPost()
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 50f;
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 1200f;
            camGo.transform.position = new Vector3(22, 14, 42);
            camGo.transform.LookAt(new Vector3(-4, 6, -30));
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.requiresDepthOption = CameraOverrideOption.On;        // stylized water reads scene depth
            data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            var orbit = camGo.AddComponent<ShowcaseOrbit>();
            orbit.enabled = false;                                       // tick to auto-orbit in Play mode

            var volumeGo = new GameObject("Global Volume");
            var volume = volumeGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ArtPaths.PostHigh);
        }

        // ------------------------------------------------------------------ helpers
        private static GameObject Place(Transform parent, string assetPath, Vector3 pos, float yaw, float scale = 1f)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[LacViet.Art] Missing asset {assetPath}");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
            go.transform.localScale = Vector3.one * scale;
            go.isStatic = !go.GetComponentInChildren<SkinnedMeshRenderer>();
            return go;
        }

        private static void Box(Transform parent, string name, Vector3 center, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent);
            go.transform.position = center;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
        }
    }
}
