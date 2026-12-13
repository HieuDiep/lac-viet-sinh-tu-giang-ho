using System.Collections.Generic;
using System.IO;
using System.Linq;
using LacViet.AI;
using LacViet.Art;
using LacViet.Art.EditorTools;
using LacViet.Beasts;
using LacViet.Combat;
using LacViet.Gameplay;
using LacViet.Minimap;
using LacViet.Player;
using LacViet.Progression;
using LacViet.Survival;
using LacViet.Survival.UI;
using LacViet.Weapons;
using LacViet.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds the one-life survival loop (T-084): the forge hub scene and the "Sinh Tử" arena, and creates the
    /// Progression/Beast config assets when missing (hand tuning is never overwritten). Since T-093 the arena is a copy
    /// of the Hạ Long map scene (M3_HaLong) without respawns, with beasts, rivals, supply jars and the escape landing
    /// spread over the landmarks, the survival HUD and the minimap routed to the landing. Source scenes are not modified.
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

        public const string LandingMarkerId = "ben_thoat_hiem";

        private static void BuildArena(ProgressionConfig progression, List<BeastConfig> beasts, Font font)
        {
            // T-093: the Sinh Tử match now happens on the ~1 km Hạ Long island (M3 scene), not the 80 m test arena.
            if (!File.Exists(M3SceneBuilder.ScenePath)) M3SceneBuilder.Build();
            Scene scene = EditorSceneManager.OpenScene(M3SceneBuilder.ScenePath, OpenSceneMode.Single);
            var mapConfig = AssetDatabase.LoadAssetAtPath<HaLongMapConfig>(M3SceneBuilder.ConfigPath);
            if (mapConfig == null) throw new System.InvalidOperationException("Missing " + M3SceneBuilder.ConfigPath + " (run the M3 builder)");
            HaLongLayout layout = HaLongLayout.Generate(new HaLongHeightField(mapConfig.settings));
            SinhTuSites.Plan plan = SinhTuSites.Make(layout, progression.extractionRadius + 1f);

            // One life: no respawning of the player or rivals.
            GameObject respawner = GameObject.Find("ArenaRespawner");
            if (respawner != null) Object.DestroyImmediate(respawner);

            GameObject playerGo = GameObject.Find("Player");
            if (playerGo == null) throw new System.InvalidOperationException("Player not found in M3 scene");
            var player = playerGo.GetComponent<Fighter>();
            var holder = playerGo.GetComponent<WeaponHolder>();

            Material pouch = LoadOrCreateMaterial("PH_LootPouch", new Color(0.85f, 0.65f, 0.25f), false);
            Material beastMat = LoadOrCreateMaterial("PH_Beast", Color.white, false);
            Material beacon = LoadOrCreateMaterial("PH_EscapeBeacon", new Color(0.3f, 0.9f, 1f, 0.45f), true);

            List<BotController> bots = PlaceRivals(layout, plan);
            var rivals = new List<Fighter>();
            foreach (var bot in bots)
            {
                var f = bot.GetComponent<Fighter>();
                rivals.Add(f);
                var drop = bot.gameObject.AddComponent<LootDropper>();
                drop.Setup(progression, pouch, new Color(0.85f, 0.65f, 0.25f));
                EditorUtility.SetDirty(drop);
                MinimapSceneTools.AddMarker(bot.gameObject, bot.name, "Hiệp khách", MinimapMarkerKind.Rival);
            }

            var beastRoot = new GameObject("Beasts").transform;
            for (int i = 0; i < SinhTuSites.Dens.Length; i++)
            {
                string beastId = SinhTuSites.Dens[i].beast;
                BeastConfig cfg = beasts.Find(b => b.beastId == beastId);
                GameObject beast = CreateBeast(beastRoot, cfg, OnGround(layout, plan.Dens[i]), i, progression, beastMat, pouch);
                bool boss = beastId == "thuong_luong";
                MinimapSceneTools.AddMarker(beast, beast.name, boss ? "Thuồng Luồng" : cfg.displayName,
                                            boss ? MinimapMarkerKind.Boss : MinimapMarkerKind.Beast);
            }

            var jarRoot = new GameObject("SupplyJars").transform;
            var jars = new List<LootPickup>();
            var chum = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.Generated + "Props/Prop_Chum.obj");
            for (int i = 0; i < SinhTuSites.JarLandmarks.Length; i++)
            {
                var go = new GameObject("Chum_" + SinhTuSites.JarLandmarks[i]);
                go.transform.SetParent(jarRoot, false);
                go.transform.position = OnGround(layout, plan.Jars[i]);
                if (chum != null) ((GameObject)PrefabUtility.InstantiatePrefab(chum, go.transform)).transform.localPosition = Vector3.zero;
                var p = go.AddComponent<LootPickup>();
                p.Setup(new LootBundle(), null, 0f, 0f);
                jars.Add(p);
                MinimapSceneTools.AddMarker(go, go.name, "Chum tiếp tế", MinimapMarkerKind.Loot);
            }

            var landing = new GameObject("BenThoatHiem");
            landing.transform.position = OnGround(layout, plan.Landing);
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
            MinimapSceneTools.AddMarker(landing, LandingMarkerId, "Bến thoát hiểm", MinimapMarkerKind.Objective);

            // The minimap (added by the M3 builder) routes to the escape boat from the start.
            var minimap = Object.FindFirstObjectByType<MinimapController>();
            if (minimap == null)
                minimap = MinimapSceneTools.AddMinimap(mapConfig, layout, playerGo.transform, Camera.main, LandingMarkerId);
            minimap.DefaultTargetId = LandingMarkerId;
            EditorUtility.SetDirty(minimap);

            // Out-of-bounds safety net also covers the extra rivals.
            var guard = Object.FindFirstObjectByType<OutOfBoundsGuard>();
            if (guard != null)
            {
                var motors = new List<CharacterMotor> { playerGo.GetComponent<CharacterMotor>() };
                foreach (var bot in bots) motors.Add(bot.GetComponent<CharacterMotor>());
                var spawns = layout.Spawns.Select(sp => new Vector3(sp.X, sp.Y, sp.Z)).ToList();
                HaLongMapSettings ms = mapConfig.settings;
                guard.Setup(motors, spawns, ms.waterLevel - ms.wadeDepth - ms.outOfBoundsDepth, ms.BoundaryRadius + ms.outOfBoundsMargin);
                EditorUtility.SetDirty(guard);
            }

            var hud = new GameObject("SurvivalHud").AddComponent<SurvivalHud>();
            hud.SetFont(font);
            var session = new GameObject("SinhTuMatch").AddComponent<MatchSession>();
            session.Setup(progression, player, holder, point, hud, rivals, jars);
            EditorUtility.SetDirty(session);
            EditorUtility.SetDirty(hud);
            EditorUtility.SetDirty(point);

            EditorSceneManager.SaveScene(scene, ArenaPath);
            Debug.Log($"[SinhTu] arena on Hạ Long: {rivals.Count} rivals, {SinhTuSites.Dens.Length} beasts, {jars.Count} jars, " +
                      $"landing at {landing.transform.position}");
        }

        private static Vector3 OnGround(HaLongLayout layout, MapPoint p) =>
            new Vector3(p.x, layout.Field.Height(p.x, p.z) + 0.05f, p.z);

        /// <summary>
        /// Moves the three M2 bots to rival camps and adds a copy of each (6 rivals on the big map), each with a
        /// weapon lying next to its camp so nobody fights bare-handed for long.
        /// </summary>
        private static List<BotController> PlaceRivals(HaLongLayout layout, SinhTuSites.Plan plan)
        {
            var originals = Object.FindObjectsByType<BotController>(FindObjectsSortMode.None).OrderBy(b => b.name).ToList();
            if (originals.Count == 0) throw new System.InvalidOperationException("No bots in the M3 scene");
            var bots = new List<BotController>(originals);
            for (int i = 0; bots.Count < plan.Rivals.Count; i++)
            {
                BotController src = originals[i % originals.Count];
                GameObject copy = Object.Instantiate(src.gameObject, src.transform.parent);
                copy.name = src.name + "_" + (i + 2);
                var bot = copy.GetComponent<BotController>();
                bot.Setup(bot.Config, copy.GetComponent<Fighter>(), copy.GetComponent<WeaponHolder>(), 10 + i);
                EditorUtility.SetDirty(bot);
                bots.Add(bot);
            }

            GameObject pickups = GameObject.Find("WeaponPickups");
            int weaponCount = pickups != null ? pickups.transform.childCount : 0;
            for (int i = 0; i < bots.Count; i++)
            {
                Vector3 camp = OnGround(layout, plan.Rivals[i]);
                bots[i].GetComponent<CharacterMotor>().transform.SetPositionAndRotation(camp, Quaternion.Euler(0f, i * 61f, 0f));
                if (weaponCount == 0) continue;
                Transform src = pickups.transform.GetChild(i % weaponCount);
                GameObject w = Object.Instantiate(src.gameObject, pickups.transform);
                w.name = src.name + "_Camp_" + i;
                w.transform.position = camp + new Vector3(2.5f, 0.4f, 0f);
            }
            return bots;
        }

        private static GameObject CreateBeast(Transform parent, BeastConfig cfg, Vector3 den, int index, ProgressionConfig progression,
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
            return go;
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
