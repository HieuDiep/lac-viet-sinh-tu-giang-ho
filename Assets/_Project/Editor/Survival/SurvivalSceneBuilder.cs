using System.Collections.Generic;
using System.IO;
using LacViet.AI;
using LacViet.Art;
using LacViet.Art.EditorTools;
using LacViet.Beasts;
using LacViet.Combat;
using LacViet.Gameplay;
using LacViet.Player;
using LacViet.Progression;
using LacViet.Survival;
using LacViet.Survival.UI;
using LacViet.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds the one-life survival loop (T-084): the forge hub scene and the "Sinh Tử" arena (a copy of the M2 arena
    /// without respawns, plus beasts, supply jars, the escape landing and the survival HUD), and creates the
    /// Progression/Beast config assets when missing (hand tuning is never overwritten). M2_Combat.unity is not modified.
    /// Menu: LacViet/Build Survival Scenes. Batchmode: -executeMethod LacViet.EditorTools.SurvivalSceneBuilder.BuildFromCommandLine -quit
    /// </summary>
    public static class SurvivalSceneBuilder
    {
        public const string SceneDir = "Assets/_Project/Scenes/Survival";
        public const string HubPath = SceneDir + "/" + SurvivalGame.HubScene + ".unity";
        public const string ArenaPath = SceneDir + "/" + SurvivalGame.ArenaScene + ".unity";
        public const string ProgressionPath = "Assets/_Project/Config/Survival/ProgressionConfig.asset";
        private const string BeastDir = "Assets/_Project/Config/Beasts";
        private const string WeaponDir = "Assets/_Project/Config/Weapons";
        private const string CombatConfigPath = "Assets/_Project/Config/Combat/CombatConfig.asset";
        private const string MaterialDir = "Assets/_Project/Art/Placeholder/Materials";
        private const string FontPath = "Assets/_Project/Art/Fonts/Inter-Regular.ttf";

        [MenuItem("LacViet/Build Survival Scenes (Lò rèn + Sinh Tử)")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        public static void BuildFromCommandLine() => Build();

        public static void Build()
        {
            EnsureFolder(SceneDir);
            if (!File.Exists(M2SceneBuilder.ScenePath)) M2SceneBuilder.Build();
            ProgressionConfig progression = EnsureProgressionConfig();
            var beasts = new List<BeastConfig>();
            foreach (string id in BeastPresets.Ids) beasts.Add(EnsureBeast(id));
            Font font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            BuildHub(progression, font);
            BuildArena(progression, beasts, font);

            AddScenesToBuildSettings(HubPath, ArenaPath);
            AssetDatabase.SaveAssets();
            Debug.Log("[SurvivalSceneBuilder] Built " + HubPath + " and " + ArenaPath);
        }

        // ---------------- Configs ----------------

        public static ProgressionConfig EnsureProgressionConfig()
        {
            EnsureFolder(Path.GetDirectoryName(ProgressionPath).Replace('\\', '/'));
            var cfg = AssetDatabase.LoadAssetAtPath<ProgressionConfig>(ProgressionPath);
            if (cfg != null) return cfg;
            string[] files = { "W_Kiem", "W_Dao", "W_Thuong", "W_Con", "W_SongDao", "W_QuatSat" };
            var weapons = new WeaponConfig[files.Length];
            for (int i = 0; i < files.Length; i++)
            {
                weapons[i] = AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponDir}/{files[i]}.asset");
                if (weapons[i] == null) throw new System.InvalidOperationException($"Missing {WeaponDir}/{files[i]}.asset (run the M2 builder)");
            }
            cfg = ScriptableObject.CreateInstance<ProgressionConfig>();
            ProgressionPresets.ApplyDefaults(cfg, weapons);
            AssetDatabase.CreateAsset(cfg, ProgressionPath);
            return cfg;
        }

        private static BeastConfig EnsureBeast(string id)
        {
            EnsureFolder(BeastDir);
            string path = $"{BeastDir}/Beast_{id}.asset";
            var beast = AssetDatabase.LoadAssetAtPath<BeastConfig>(path);
            if (beast != null) return beast;

            var baseCombat = AssetDatabase.LoadAssetAtPath<CombatConfig>(CombatConfigPath);
            var baseMove = AssetDatabase.LoadAssetAtPath<MovementConfig>(M1SceneBuilder.MovementConfigPath);
            if (baseCombat == null || baseMove == null) throw new System.InvalidOperationException("Missing combat/movement configs (run the M2 builder)");
            var combat = Object.Instantiate(baseCombat);
            var move = Object.Instantiate(baseMove);
            var attack = ScriptableObject.CreateInstance<WeaponConfig>();
            beast = ScriptableObject.CreateInstance<BeastConfig>();
            BeastPresets.Apply(id, beast, attack, combat, move);
            AssetDatabase.CreateAsset(combat, $"{BeastDir}/Beast_{id}_Combat.asset");
            AssetDatabase.CreateAsset(move, $"{BeastDir}/Beast_{id}_Movement.asset");
            AssetDatabase.CreateAsset(attack, $"{BeastDir}/Beast_{id}_Attack.asset");
            AssetDatabase.CreateAsset(beast, path);
            return beast;
        }

        // ---------------- Hub ----------------

        private static void BuildHub(ProgressionConfig progression, Font font)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.11f, 0.08f);
            camGo.AddComponent<AudioListener>();

            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();

            var hub = new GameObject("ForgeHub").AddComponent<ForgeHubScreen>();
            hub.Setup(progression, font);
            EditorUtility.SetDirty(hub);
            EditorSceneManager.SaveScene(scene, HubPath);
        }

        // ---------------- Arena ----------------

        /// <summary>Beast dens inside the 80 m M1/M2 arena, clear of the test geometry and the village.</summary>
        private static readonly (string id, Vector3 den)[] Dens =
        {
            ("ho", new Vector3(30f, 0.05f, -30f)),
            ("trau_rung", new Vector3(-27f, 0.05f, -22f)),
            ("khi", new Vector3(-32f, 0.05f, 4f)),
            ("khi", new Vector3(-30f, 0.05f, 8f)),
            ("ran", new Vector3(30f, 0.05f, 10f)), // hươu sao has no model yet (T-085): its dens hold cobras
            ("ran", new Vector3(26f, 0.05f, 14f)),
            ("thuong_luong", new Vector3(0f, 0.05f, 34f)),
        };

        private static readonly Vector3[] Jars =
        {
            new Vector3(-35f, 0f, -6f), new Vector3(35f, 0f, 20f), new Vector3(-6f, 0f, -35f),
            new Vector3(15f, 0f, 36f), new Vector3(-36f, 0f, 18f),
        };

        private static readonly Vector3 LandingPosition = new Vector3(34f, 0f, -10f);

        private static void BuildArena(ProgressionConfig progression, List<BeastConfig> beasts, Font font)
        {
            Scene scene = EditorSceneManager.OpenScene(M2SceneBuilder.ScenePath, OpenSceneMode.Single);

            // One life: no respawning of the player or rivals.
            GameObject respawner = GameObject.Find("ArenaRespawner");
            if (respawner != null) Object.DestroyImmediate(respawner);

            GameObject playerGo = GameObject.Find("Player");
            if (playerGo == null) throw new System.InvalidOperationException("Player not found in M2 scene");
            var player = playerGo.GetComponent<Fighter>();
            var holder = playerGo.GetComponent<WeaponHolder>();

            Material pouch = LoadOrCreateMaterial("PH_LootPouch", new Color(0.85f, 0.65f, 0.25f), false);
            Material beastMat = LoadOrCreateMaterial("PH_Beast", Color.white, false);
            Material beacon = LoadOrCreateMaterial("PH_EscapeBeacon", new Color(0.3f, 0.9f, 1f, 0.45f), true);

            var rivals = new List<Fighter>();
            foreach (var bot in Object.FindObjectsByType<BotController>(FindObjectsSortMode.None))
            {
                var f = bot.GetComponent<Fighter>();
                rivals.Add(f);
                var drop = bot.gameObject.AddComponent<LootDropper>();
                drop.Setup(progression, pouch, new Color(0.85f, 0.65f, 0.25f));
                EditorUtility.SetDirty(drop);
            }

            var beastRoot = new GameObject("Beasts").transform;
            for (int i = 0; i < Dens.Length; i++)
            {
                BeastConfig cfg = beasts.Find(b => b.beastId == Dens[i].id);
                CreateBeast(beastRoot, cfg, Dens[i].den, i, progression, beastMat, pouch);
            }

            var jarRoot = new GameObject("SupplyJars").transform;
            var jars = new List<LootPickup>();
            var chum = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.Generated + "Props/Prop_Chum.obj");
            for (int i = 0; i < Jars.Length; i++)
            {
                var go = new GameObject("Chum_" + i);
                go.transform.SetParent(jarRoot, false);
                go.transform.position = Jars[i];
                if (chum != null) ((GameObject)PrefabUtility.InstantiatePrefab(chum, go.transform)).transform.localPosition = Vector3.zero;
                var p = go.AddComponent<LootPickup>();
                p.Setup(new LootBundle(), null, 0f, 0f);
                jars.Add(p);
            }

            var landing = new GameObject("BenThoatHiem");
            landing.transform.position = LandingPosition;
            var drum = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.Generated + "Props/Prop_TrongDong.obj");
            if (drum != null) ((GameObject)PrefabUtility.InstantiatePrefab(drum, landing.transform)).transform.localPosition = new Vector3(2.5f, 0f, 0f);
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.name = "PH_EscapeBeacon";
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            beam.transform.SetParent(landing.transform, false);
            beam.transform.localPosition = new Vector3(0f, 6f, 0f);
            beam.transform.localScale = new Vector3(progression.extractionRadius * 2f, 6f, progression.extractionRadius * 2f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = beacon;
            var point = landing.AddComponent<ExtractionPoint>();
            point.Setup(progression.extractionOpensAfter, progression.extractionHoldSeconds, progression.extractionRadius, beam);

            var hud = new GameObject("SurvivalHud").AddComponent<SurvivalHud>();
            hud.SetFont(font);
            var session = new GameObject("SinhTuMatch").AddComponent<MatchSession>();
            session.Setup(progression, player, holder, point, hud, rivals, jars);
            EditorUtility.SetDirty(session);
            EditorUtility.SetDirty(hud);
            EditorUtility.SetDirty(point);

            EditorSceneManager.SaveScene(scene, ArenaPath);
        }

        private static void CreateBeast(Transform parent, BeastConfig cfg, Vector3 den, int index, ProgressionConfig progression,
            Material bodyMat, Material pouchMat)
        {
            var go = new GameObject("Beast_" + cfg.beastId + "_" + index);
            go.transform.SetParent(parent, false);
            go.transform.position = den;
            go.AddComponent<CharacterController>();
            var motor = go.AddComponent<CharacterMotor>();
            var fighter = go.AddComponent<Fighter>();
            var beast = go.AddComponent<BeastController>();
            var link = go.AddComponent<CombatCharacter>();
            var drop = go.AddComponent<LootDropper>();

            motor.Setup(cfg.movement, beast, null); // world-relative movement
            fighter.Setup(cfg.combat, cfg.attack, beast);
            beast.Setup(cfg, fighter, motor, index);
            link.SetReferences(beast, null);
            drop.Setup(progression, pouchMat, cfg.bodyColor);
            Component visual = AddBeastModel(go, cfg, fighter, beast, bodyMat);
            foreach (var c in new Object[] { motor, fighter, beast, link, drop, visual }) EditorUtility.SetDirty(c);
        }

        /// <summary>T-085: beast id → T-046 model prefab (<see cref="BeastBuilder"/>). Hươu sao has none yet.</summary>
        public static readonly (string id, string prefab)[] BeastModels =
        {
            ("ho", "Beast_Ho"),
            ("trau_rung", "Beast_TrauRung"),
            ("khi", "Beast_Khi"),
            ("ran", "Beast_Ran"),
            ("thuong_luong", "Boss_ThuongLuong"),
        };

        public static string BeastModelPath(string beastId)
        {
            foreach (var m in BeastModels)
                if (m.id == beastId) return BeastBuilder.PrefabPath(m.prefab);
            return null;
        }

        /// <summary>Puts the low-poly model under the beast and drives it from combat events;
        /// falls back to the PLACEHOLDER primitive body (U-020) only when no model exists for the id.</summary>
        private static Component AddBeastModel(GameObject go, BeastConfig cfg, Fighter fighter, BeastController beast, Material placeholderMat)
        {
            string path = BeastModelPath(cfg.beastId);
            var prefab = path != null ? AssetDatabase.LoadAssetAtPath<GameObject>(path) : null;
            BeastRig rig = prefab != null ? prefab.GetComponent<BeastRig>() : null;
            if (rig == null)
            {
                if (path != null) Debug.LogWarning($"[SinhTu] Beast model missing or without BeastRig: {path}. Using placeholder.");
                var visual = go.AddComponent<BeastVisual>();
                visual.Build(cfg, fighter, placeholderMat);
                return visual;
            }

            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab, go.transform);
            model.name = "Model";
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity; // T-046 beasts face +Z like the motor
            model.transform.localScale = Vector3.one;
            var driver = go.AddComponent<BeastRigDriver>();
            driver.Setup(fighter, beast, model.GetComponent<BeastRig>());
            return driver;
        }

        // ---------------- Helpers ----------------

        private static Material LoadOrCreateMaterial(string name, Color color, bool transparent)
        {
            EnsureFolder(MaterialDir);
            string path = $"{MaterialDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            Shader shader = Shader.Find(transparent ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (transparent && mat.HasProperty("_Surface"))
            {
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetOverrideTag("RenderType", "Transparent");
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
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

        /// <summary>Hub first (the game starts at the forge), then the arena; other scenes keep their order after them.</summary>
        private static void AddScenesToBuildSettings(params string[] first)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => System.Array.IndexOf(first, s.path) >= 0);
            for (int i = first.Length - 1; i >= 0; i--) scenes.Insert(0, new EditorBuildSettingsScene(first[i], true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
