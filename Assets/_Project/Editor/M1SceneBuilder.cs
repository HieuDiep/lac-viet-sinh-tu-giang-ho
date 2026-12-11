using System.IO;
using System.Linq;
using LacViet.Art.EditorTools;
using LacViet.CameraSystem;
using LacViet.Input;
using LacViet.Input.Touch;
using LacViet.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Generates the Milestone 1 movement test arena from code so it is reproducible and reviewable in git.
    /// Menu: LacViet/Build M1 Movement Scene. Batchmode: -executeMethod LacViet.EditorTools.M1SceneBuilder.BuildFromCommandLine
    /// </summary>
    public static class M1SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Test/M1_Movement.unity";
        private const string ConfigDir = "Assets/_Project/Config/Movement";
        public const string MovementConfigPath = ConfigDir + "/PlayerMovement.asset";
        public const string AnimationConfigPath = ConfigDir + "/PlayerAnimation.asset";
        public const string CharacterModelPath = "Assets/_Project/Prefabs/Characters/VN_Male_VoSi.prefab"; // T-042 costume on the Quaternius body
        public const string SwordPath = ArtPaths.Weapons + "FBX/Sword.fbx";
        private const float ModelYawOffset = 180f;
        private const float SwordLengthMeters = 0.95f; // visual only; weapon stats live in M2 combat configs
        // Stylized (LacViet/StylizedLit) materials for the test geometry; colours only, no textures.
        private const string MaterialDir = "Assets/_Project/Art/Materials/M1";
        private const string UiFontPath = "Assets/_Project/Art/Fonts/Inter-Regular.ttf";

        [MenuItem("LacViet/Build M1 Movement Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void BuildFromCommandLine()
        {
            try
            {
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
            EnsureFolder(ConfigDir);
            EnsureFolder(MaterialDir);
            EnsureFolder(Path.GetDirectoryName(ScenePath).Replace('\\', '/'));

            var movement = LoadOrCreate<MovementConfig>(MovementConfigPath);
            var animCfg = LoadOrCreate<CharacterAnimationConfig>(AnimationConfigPath);
            var cameraCfg = LoadOrCreate<CameraConfig>($"{ConfigDir}/PlayerCamera.asset");
            var inputCfg = LoadOrCreate<InputConfig>($"{ConfigDir}/PlayerInput.asset");

            var matGround = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.GroundMaterial)
                            ?? LoadOrCreateMaterial("M1_Ground", new Color32(0x7a, 0xa6, 0x4a, 0xff));
            var matWall = LoadOrCreateMaterial("M1_RammedEarth", new Color32(0xb8, 0x9a, 0x74, 0xff));
            var matRamp = LoadOrCreateMaterial("M1_Wood", new Color32(0x8a, 0x5a, 0x36, 0xff));
            var matProp = LoadOrCreateMaterial("M1_Terracotta", new Color32(0xa8, 0x55, 0x38, 0xff));
            var controller = PlayerAnimatorBuilder.Build(movement, animCfg);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            var arena = new GameObject("Arena").transform;
            BuildArena(arena, matGround, matWall, matRamp, matProp);
            M1WallDressing.Dress(arena,
                LoadOrCreateMaterial("M1_RoofTile", new Color32(0x9c, 0x4a, 0x2e, 0xff)),
                LoadOrCreateMaterial("M1_Stone", new Color32(0x6e, 0x6a, 0x62, 0xff)));
            M1SceneDressing.Dress(arena, matGround);

            GameObject touchRoot = BuildTouchUi(inputCfg, out TouchControls touchControls);
            BuildPlayerAndCamera(movement, animCfg, controller, cameraCfg, inputCfg, touchControls);
            touchRoot.transform.SetAsLastSibling();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[M1SceneBuilder] Built {ScenePath}");
        }

        // ---------- World ----------

        private static void BuildLighting()
        {
            var sun = new GameObject("Sun");
            var light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.5f;
            light.color = new Color32(0xff, 0xe7, 0xc2, 0xff);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.8f;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var sky = AssetDatabase.LoadAssetAtPath<Material>(ArtPaths.SkyMaterial);
            if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(0x9c, 0xc3, 0xe6, 0xff);
            RenderSettings.ambientEquatorColor = new Color32(0xd8, 0xcd, 0xb0, 0xff);
            RenderSettings.ambientGroundColor = new Color32(0x6b, 0x64, 0x50, 0xff);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(0xcf, 0xd9, 0xd2, 0xff);
            RenderSettings.fogStartDistance = 70f;
            RenderSettings.fogEndDistance = 380f;
            RenderSettings.sun = light;
        }

        private static void BuildArena(Transform root, Material ground, Material wall, Material ramp, Material prop)
        {
            // Floor: top surface at y = 0.
            Box(root, "Ground", new Vector3(0f, -0.5f, 0f), new Vector3(80f, 1f, 80f), ground);

            // Perimeter walls.
            const float h = 4f;
            Box(root, "Wall_N", new Vector3(0f, h / 2f, 40f), new Vector3(80f, h, 1f), wall);
            Box(root, "Wall_S", new Vector3(0f, h / 2f, -40f), new Vector3(80f, h, 1f), wall);
            Box(root, "Wall_E", new Vector3(40f, h / 2f, 0f), new Vector3(1f, h, 80f), wall);
            Box(root, "Wall_W", new Vector3(-40f, h / 2f, 0f), new Vector3(1f, h, 80f), wall);

            // Thin wall for run/dodge-into-wall tests (0.2 m thick).
            Box(root, "ThinWall", new Vector3(0f, 1.5f, 8f), new Vector3(8f, 3f, 0.2f), wall);

            // Ramps: 30° (climbable) and 50° (too steep).
            Ramp(root, "Ramp_30deg", new Vector3(-12f, 0f, 0f), 30f, 8f, 4f, ramp);
            Ramp(root, "Ramp_50deg", new Vector3(-20f, 0f, 0f), 50f, 6f, 4f, ramp);

            // Stairs: 0.3 m risers (step offset 0.35) and a 0.5 m step that should block.
            Stairs(root, "Stairs_0.3m", new Vector3(12f, 0f, -2f), 8, 0.3f, 0.5f, 3f, prop);
            Stairs(root, "Stairs_0.5m_blocked", new Vector3(18f, 0f, -2f), 3, 0.5f, 0.6f, 3f, prop);

            // Low ceilings: 2.2 m (fits 1.8 m character) and 1.5 m (does not fit).
            Tunnel(root, "Tunnel_2.2m", new Vector3(12f, 0f, 14f), 2.2f, 2f, 6f, wall);
            Tunnel(root, "Tunnel_1.5m_blocked", new Vector3(18f, 0f, 14f), 1.5f, 2f, 6f, wall);

            // Narrow gaps: 1.0 m passes, 0.6 m blocks (character diameter 0.7 m).
            Gap(root, "Gap_1.0m", new Vector3(-12f, 0f, 14f), 1.0f, wall);
            Gap(root, "Gap_0.6m_blocked", new Vector3(-20f, 0f, 14f), 0.6f, wall);

            // Jump platforms: 1.0 m reachable, 2.0 m not.
            Box(root, "Platform_1.0m", new Vector3(0f, 0.5f, -14f), new Vector3(3f, 1f, 3f), prop);
            Box(root, "Platform_2.0m", new Vector3(5f, 1f, -14f), new Vector3(3f, 2f, 3f), prop);

            // Camera-collision corner: pillars and a corner the player can back into.
            Box(root, "Pillar_A", new Vector3(-6f, 2f, -24f), new Vector3(1f, 4f, 1f), wall);
            Box(root, "Pillar_B", new Vector3(-3f, 2f, -24f), new Vector3(1f, 4f, 1f), wall);
            Box(root, "Corner_A", new Vector3(8f, 2f, -28f), new Vector3(6f, 4f, 0.5f), wall);
            Box(root, "Corner_B", new Vector3(10.75f, 2f, -25.25f), new Vector3(0.5f, 4f, 6f), wall);

            // Scattered crates.
            for (int i = 0; i < 6; i++)
            {
                float a = i * 60f * Mathf.Deg2Rad;
                Box(root, $"Crate_{i}", new Vector3(Mathf.Cos(a) * 26f, 0.5f, Mathf.Sin(a) * 26f), Vector3.one, prop);
            }
        }

        private static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            go.isStatic = true;
            return go;
        }

        /// <summary>A slab whose top surface rises at <paramref name="angle"/> from <paramref name="start"/> along +Z.</summary>
        private static void Ramp(Transform parent, string name, Vector3 start, float angle, float length, float width, Material mat)
        {
            const float thickness = 0.4f;
            float rad = angle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(0f, Mathf.Sin(rad), Mathf.Cos(rad));
            Vector3 up = new Vector3(0f, Mathf.Cos(rad), -Mathf.Sin(rad));
            Vector3 center = start + dir * (length / 2f) - up * (thickness / 2f);
            var go = Box(parent, name, center, new Vector3(width, thickness, length), mat);
            go.transform.localRotation = Quaternion.Euler(-angle, 0f, 0f);
            // Block behind the top so the ramp leads onto a landing.
            float topY = Mathf.Sin(rad) * length;
            float topZ = start.z + Mathf.Cos(rad) * length;
            Box(parent, name + "_Landing", new Vector3(start.x, topY / 2f, topZ + 1.5f), new Vector3(width, topY, 3f), mat);
        }

        private static void Stairs(Transform parent, string name, Vector3 start, int steps, float rise, float run, float width, Material mat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            for (int i = 0; i < steps; i++)
            {
                float hgt = rise * (i + 1);
                Box(root, $"Step_{i}", start + new Vector3(0f, hgt / 2f, i * run + run / 2f), new Vector3(width, hgt, run), mat);
            }
        }

        private static void Tunnel(Transform parent, string name, Vector3 start, float clearance, float width, float length, Material mat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            const float wallT = 0.4f, roofT = 0.4f;
            Vector3 c = start + new Vector3(0f, 0f, length / 2f);
            Box(root, "Left", c + new Vector3(-(width + wallT) / 2f, (clearance + roofT) / 2f, 0f), new Vector3(wallT, clearance + roofT, length), mat);
            Box(root, "Right", c + new Vector3((width + wallT) / 2f, (clearance + roofT) / 2f, 0f), new Vector3(wallT, clearance + roofT, length), mat);
            Box(root, "Roof", c + new Vector3(0f, clearance + roofT / 2f, 0f), new Vector3(width + 2f * wallT, roofT, length), mat);
        }

        private static void Gap(Transform parent, string name, Vector3 center, float gap, Material mat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            const float w = 3f, hgt = 3f, t = 0.5f;
            Box(root, "Left", center + new Vector3(-(gap + w) / 2f, hgt / 2f, 0f), new Vector3(w, hgt, t), mat);
            Box(root, "Right", center + new Vector3((gap + w) / 2f, hgt / 2f, 0f), new Vector3(w, hgt, t), mat);
        }

        // ---------- Player & camera ----------

        private static void BuildPlayerAndCamera(MovementConfig movement, CharacterAnimationConfig animCfg,
            RuntimeAnimatorController controller, CameraConfig cameraCfg, InputConfig inputCfg, TouchControls touch)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -4f);
            player.AddComponent<CharacterController>();
            var input = player.AddComponent<PlayerInputSource>();
            input.Setup(inputCfg, touch);
            var motor = player.AddComponent<CharacterMotor>();

            Animator animator = BuildCharacterVisual(player.transform, movement, controller);
            var bridge = player.AddComponent<PlayerAnimatorBridge>();
            bridge.Setup(motor, animator, animCfg);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 600f;
            cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            var camData = cam.GetUniversalAdditionalCameraData();
            camData.renderPostProcessing = true;
            camData.antialiasing = AntialiasingMode.FastApproximateAntialiasing;

            var post = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ArtPaths.PostHigh);
            if (post != null)
            {
                var volume = new GameObject("Global Volume").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = post;
            }
            var orbit = camGo.AddComponent<ThirdPersonCamera>();
            orbit.Setup(cameraCfg, player.transform, input);

            motor.Setup(movement, input, camGo.transform);

            EditorUtility.SetDirty(input);
            EditorUtility.SetDirty(motor);
            EditorUtility.SetDirty(orbit);
            EditorUtility.SetDirty(bridge);
        }

        /// <summary>
        /// Quaternius base character (CC0, ASSET_REGISTER A-003), scaled so its height matches the
        /// CharacterController. Purely visual: no colliders, no root motion.
        /// </summary>
        private static Animator BuildCharacterVisual(Transform player, MovementConfig movement, RuntimeAnimatorController controller)
            => BuildCharacterVisual(player, movement, controller, CharacterModelPath, true);

        /// <summary>Shared with M2 (bots, other body models). <paramref name="sheathedSword"/> adds the M1 back sword.</summary>
        public static Animator BuildCharacterVisual(Transform player, MovementConfig movement, RuntimeAnimatorController controller,
            string modelPath, bool sheathedSword)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (prefab == null) throw new System.InvalidOperationException($"Character model missing: {modelPath}");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, player);
            model.name = "Character";
            model.transform.localPosition = Vector3.zero;
            // The Quaternius FBX faces -Z; turn it so the character looks where the motor moves (+Z).
            model.transform.localRotation = Quaternion.Euler(0f, ModelYawOffset, 0f);
            model.transform.localScale = Vector3.one;

            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                foreach (var r in renderers) b.Encapsulate(r.bounds);
                if (b.size.y > 0.01f) model.transform.localScale = Vector3.one * (movement.height / b.size.y);
                // Re-measure after scaling and stand the feet on the controller's base.
                Bounds s2 = renderers[0].bounds;
                foreach (var r in renderers) s2.Encapsulate(r.bounds);
                model.transform.position += Vector3.up * (player.position.y - s2.min.y);
                Debug.Log($"[M1SceneBuilder] Character bounds {b.size} -> scale {model.transform.localScale.x:F3}");
            }
            foreach (var c in model.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            foreach (var smr in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                smr.updateWhenOffscreen = false;

            var animator = model.GetComponent<Animator>() ?? model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;

            if (sheathedSword) AttachSword(model);
            return animator;
        }

        /// <summary>
        /// Sword sheathed diagonally across the back (hilt over the right shoulder). The M1 clips are unarmed
        /// locomotion, so a sword in the fist swings through the body; M2 draws it into hand_r with sword clips.
        /// </summary>
        private static void AttachSword(GameObject model)
        {
            Transform[] bones = model.GetComponentsInChildren<Transform>();
            Transform back = bones.FirstOrDefault(t => t.name.ToLowerInvariant() is "spine_03" or "chest" or "spine.003")
                             ?? bones.FirstOrDefault(t => t.name.ToLowerInvariant().StartsWith("spine"));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SwordPath);
            if (back == null || prefab == null)
            {
                Debug.LogWarning("[M1SceneBuilder] spine bone or sword missing; character stays unarmed.");
                return;
            }
            var sword = (GameObject)PrefabUtility.InstantiatePrefab(prefab, back);
            sword.name = "Sword_Sheathed";
            foreach (var c in sword.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

            var mf = sword.GetComponentInChildren<MeshFilter>();
            var rs = sword.GetComponentsInChildren<Renderer>();
            if (mf == null || mf.sharedMesh == null || rs.Length == 0) return;

            // Scale the blade to a real one-handed length (the bone carries the FBX unit scale).
            Bounds wb = WorldBounds(rs);
            float longest = Mathf.Max(wb.size.x, Mathf.Max(wb.size.y, wb.size.z));
            if (longest > 1e-3f) sword.transform.localScale *= SwordLengthMeters / longest;

            // Align the mesh's long axis with a diagonal across the back, hilt (mesh +axis end) up-right.
            Vector3 ext = mf.sharedMesh.bounds.extents;
            Vector3 axis = ext.x >= ext.y && ext.x >= ext.z ? Vector3.right : ext.y >= ext.z ? Vector3.up : Vector3.forward;
            Vector3 current = mf.transform.TransformDirection(axis).normalized;
            Transform root = model.transform.parent != null ? model.transform.parent : model.transform; // player axes
            Vector3 target = (root.up * 0.85f + root.right * 0.5f).normalized;
            sword.transform.rotation = Quaternion.FromToRotation(current, target) * sword.transform.rotation;

            // Centre it just behind the shoulder blades.
            wb = WorldBounds(rs);
            Vector3 anchor = back.position - root.forward * 0.2f + root.up * 0.05f;
            sword.transform.position += anchor - wb.center;
            Debug.Log($"[M1SceneBuilder] Sword sheathed on {back.name}, length {longest:F2} m -> {SwordLengthMeters} m");
        }

        private static Bounds WorldBounds(Renderer[] rs)
        {
            Bounds b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ---------- Touch UI ----------

        private static GameObject BuildTouchUi(InputConfig inputCfg, out TouchControls touchControls)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var canvasGo = new GameObject("TouchControls", typeof(RectTransform));
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            touchControls = canvasGo.AddComponent<TouchControls>();

            var safe = NewRect("SafeArea", canvasGo.transform, Vector2.zero, Vector2.one);
            safe.gameObject.AddComponent<SafeArea>();

            Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            // Built-in LegacyRuntime.ttf lacks Vietnamese glyphs (ả, ạ...), and OS fonts are unavailable on WebGL,
            // so ship Inter (SIL OFL 1.1, see Docs/ASSET_REGISTER.md).
            Font font = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            if (font == null)
            {
                Debug.LogWarning($"[M1SceneBuilder] {UiFontPath} missing; Vietnamese labels will lose diacritics.");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            // Left: floating joystick area.
            var moveArea = NewRect("MoveArea", safe, new Vector2(0f, 0f), new Vector2(0.4f, 0.75f));
            AddInvisibleRaycastTarget(moveArea.gameObject);
            var joystick = moveArea.gameObject.AddComponent<VirtualJoystick>();
            var stickBase = NewRect("Base", moveArea, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            stickBase.sizeDelta = new Vector2(240f, 240f);
            stickBase.anchoredPosition = new Vector2(-150f, -120f);
            var baseImg = stickBase.gameObject.AddComponent<Image>();
            baseImg.sprite = circle; baseImg.color = new Color(1f, 1f, 1f, 0.25f); baseImg.raycastTarget = false;
            var knob = NewRect("Knob", stickBase, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            knob.sizeDelta = new Vector2(110f, 110f);
            var knobImg = knob.gameObject.AddComponent<Image>();
            knobImg.sprite = circle; knobImg.color = new Color(1f, 1f, 1f, 0.6f); knobImg.raycastTarget = false;
            joystick.Setup(stickBase, knob, 110f);

            // Right: drag to look.
            var lookArea = NewRect("LookArea", safe, new Vector2(0.4f, 0f), new Vector2(1f, 1f));
            AddInvisibleRaycastTarget(lookArea.gameObject);
            var look = lookArea.gameObject.AddComponent<TouchLookArea>();

            // Buttons (later siblings draw and receive input on top of the look area).
            var jump = MakeButton(safe, "JumpButton", "Nhảy", new Vector2(-170f, 170f), 170f, circle, font);
            var dodge = MakeButton(safe, "DodgeButton", "Né", new Vector2(-370f, 120f), 140f, circle, font);
            var sprint = MakeButton(safe, "SprintButton", "Chạy", new Vector2(-150f, 380f), 120f, circle, font);

            touchControls.Setup(inputCfg, safe.gameObject, joystick, look, jump, dodge, sprint);
            EditorUtility.SetDirty(touchControls);
            return canvasGo;
        }

        private static TouchButton MakeButton(RectTransform parent, string name, string label, Vector2 fromBottomRight,
            float size, Sprite sprite, Font font)
        {
            var rt = NewRect(name, parent, new Vector2(1f, 0f), new Vector2(1f, 0f));
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = fromBottomRight;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            var button = rt.gameObject.AddComponent<TouchButton>();
            button.Setup(img);

            var textRt = NewRect("Label", rt, Vector2.zero, Vector2.one);
            var text = textRt.gameObject.AddComponent<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = Mathf.RoundToInt(size * 0.22f);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return button;
        }

        private static RectTransform NewRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        private static void AddInvisibleRaycastTarget(GameObject go)
        {
            var img = go.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f);
            img.raycastTarget = true;
        }

        // ---------- Assets ----------

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material LoadOrCreateMaterial(string name, Color color)
        {
            string path = $"{MaterialDir}/{name}.mat";
            Shader shader = Shader.Find(ArtPaths.LitShader);
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader) mat.shader = shader;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
