using System.IO;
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
        private const string MaterialDir = "Assets/_Project/Art/Placeholder/Materials";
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

            var movement = LoadOrCreate<MovementConfig>($"{ConfigDir}/PlayerMovement.asset");
            var cameraCfg = LoadOrCreate<CameraConfig>($"{ConfigDir}/PlayerCamera.asset");
            var inputCfg = LoadOrCreate<InputConfig>($"{ConfigDir}/PlayerInput.asset");

            var matGround = LoadOrCreateMaterial("PH_Ground", new Color(0.36f, 0.42f, 0.30f));
            var matWall = LoadOrCreateMaterial("PH_Wall", new Color(0.62f, 0.58f, 0.50f));
            var matRamp = LoadOrCreateMaterial("PH_Ramp", new Color(0.55f, 0.40f, 0.28f));
            var matProp = LoadOrCreateMaterial("PH_Prop", new Color(0.70f, 0.30f, 0.22f));
            var matPlayer = LoadOrCreateMaterial("PH_Player", new Color(0.15f, 0.35f, 0.70f));

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            var arena = new GameObject("Arena").transform;
            BuildArena(arena, matGround, matWall, matRamp, matProp);

            GameObject touchRoot = BuildTouchUi(inputCfg, out TouchControls touchControls);
            BuildPlayerAndCamera(movement, cameraCfg, inputCfg, touchControls, matPlayer);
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
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.80f);
            RenderSettings.ambientEquatorColor = new Color(0.45f, 0.45f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.25f, 0.23f, 0.20f);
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

        private static void BuildPlayerAndCamera(MovementConfig movement, CameraConfig cameraCfg, InputConfig inputCfg,
            TouchControls touch, Material playerMat)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 0.05f, -4f);
            player.AddComponent<CharacterController>();
            var input = player.AddComponent<PlayerInputSource>();
            input.Setup(inputCfg, touch);
            var motor = player.AddComponent<CharacterMotor>();

            // PLACEHOLDER visual (see Docs/ASSET_REGISTER.md): capsule body + facing marker.
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PH_Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, movement.height / 2f, 0f);
            body.transform.localScale = new Vector3(movement.radius * 2f, movement.height / 2f, movement.radius * 2f);
            body.GetComponent<MeshRenderer>().sharedMaterial = playerMat;

            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "PH_Facing";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(player.transform, false);
            nose.transform.localPosition = new Vector3(0f, movement.height * 0.8f, movement.radius);
            nose.transform.localScale = new Vector3(0.2f, 0.12f, 0.25f);
            nose.GetComponent<MeshRenderer>().sharedMaterial = playerMat;

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 60f;
            camGo.AddComponent<AudioListener>();
            var orbit = camGo.AddComponent<ThirdPersonCamera>();
            orbit.Setup(cameraCfg, player.transform, input);

            motor.Setup(movement, input, camGo.transform);

            EditorUtility.SetDirty(input);
            EditorUtility.SetDirty(motor);
            EditorUtility.SetDirty(orbit);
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
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            AssetDatabase.CreateAsset(mat, path);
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
