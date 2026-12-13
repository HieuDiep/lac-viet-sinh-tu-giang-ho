using System.Collections.Generic;
using System.IO;
using System.Linq;
using LacViet.Art.EditorTools;
using LacViet.AI;
using LacViet.Combat;
using LacViet.Gameplay;
using LacViet.Input;
using LacViet.Input.Touch;
using LacViet.Player;
using LacViet.Weapons;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds the Milestone 2 combat arena on top of the M1 arena: the player gets combat, weapons and khinh công,
    /// three bots (Dễ/Thường/Khó) and weapon pickups are added, plus touch buttons for attack/block/pick up/switch.
    /// Menu: LacViet/Build M2 Combat Scene. Batchmode: -executeMethod LacViet.EditorTools.M2SceneBuilder.BuildFromCommandLine
    /// Config assets are created only when missing, so hand tuning is never overwritten.
    /// </summary>
    public static class M2SceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Test/M2_Combat.unity";
        private const string CombatDir = "Assets/_Project/Config/Combat";
        private const string WeaponDir = "Assets/_Project/Config/Weapons";
        private const string AIDir = "Assets/_Project/Config/AI";
        private const string MovementConfigPath = "Assets/_Project/Config/Movement/PlayerMovement.asset";
        private const string MaterialDir = "Assets/_Project/Art/Placeholder/Materials";

        [MenuItem("LacViet/Build M2 Combat Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>
        /// Batchmode entry point; run with -quit. Does not call EditorApplication.Exit: calling it together with -quit
        /// crashed Unity 6000.3 on exit (0xC0000005) after the scene was saved. An exception makes batchmode exit non-zero.
        /// </summary>
        public static void BuildFromCommandLine()
        {
            Build();
        }

        public static void Build()
        {
            // 1. Start from the M1 arena (rebuilt and left open).
            M1SceneBuilder.Build();
            Scene scene = SceneManager.GetActiveScene();

            EnsureFolder(CombatDir);
            EnsureFolder(WeaponDir);
            EnsureFolder(AIDir);
            EnsureFolder(MaterialDir);

            // 2. Config assets.
            var combat = LoadOrCreate<CombatConfig>($"{CombatDir}/CombatConfig.asset", null);
            var qingGong = LoadOrCreate<QingGongConfig>($"{CombatDir}/KhinhCongConfig.asset", null);
            var movement = AssetDatabase.LoadAssetAtPath<MovementConfig>(MovementConfigPath);
            if (movement == null) throw new System.InvalidOperationException("Missing " + MovementConfigPath + " (M1SceneBuilder should create it)");

            WeaponConfig unarmed = LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_TayKhong.asset", WeaponPresets.Unarmed);
            var weapons = new List<WeaponConfig>
            {
                LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_Kiem.asset", WeaponPresets.Sword),
                LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_Dao.asset", WeaponPresets.Saber),
                LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_Thuong.asset", WeaponPresets.Spear),
                LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_Con.asset", WeaponPresets.Staff),
                LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_SongDao.asset", WeaponPresets.DualBlades),
                LoadOrCreate<WeaponConfig>($"{WeaponDir}/W_QuatSat.asset", WeaponPresets.IronFan),
            };

            var botEasy = LoadOrCreate<BotConfig>($"{AIDir}/Bot_De.asset", b => b.ApplyPreset(BotDifficulty.Easy));
            var botNormal = LoadOrCreate<BotConfig>($"{AIDir}/Bot_Thuong.asset", b => b.ApplyPreset(BotDifficulty.Normal));
            var botHard = LoadOrCreate<BotConfig>($"{AIDir}/Bot_Kho.asset", b => b.ApplyPreset(BotDifficulty.Hard));

            var animCfg = AssetDatabase.LoadAssetAtPath<CharacterAnimationConfig>(M1SceneBuilder.AnimationConfigPath);
            if (animCfg == null) throw new System.InvalidOperationException("Missing " + M1SceneBuilder.AnimationConfigPath);
            RuntimeAnimatorController fighterController = CombatAnimatorBuilder.Build(movement, animCfg);
            var matWeapon = LoadOrCreateMaterial("PH_Weapon", new Color(0.85f, 0.75f, 0.35f));

            // 3. Touch buttons for combat (live under the M1 SafeArea, so they hide/show with the other touch controls).
            GameObject touchGo = GameObject.Find("TouchControls");
            TouchControls touch = touchGo != null ? touchGo.GetComponent<TouchControls>() : null;
            RectTransform safe = touchGo != null ? touchGo.transform.Find("SafeArea") as RectTransform : null;
            if (touch == null || safe == null) throw new System.InvalidOperationException("M1 touch controls not found");
            // T-091: styled icon buttons; attack is the biggest, the rest ring it (TouchLayout).
            TouchButton attackBtn = MobileControlsKit.MakeButton(safe, TouchLayout.Attack);
            TouchButton blockBtn = MobileControlsKit.MakeButton(safe, TouchLayout.Block);
            TouchButton interactBtn = MobileControlsKit.MakeButton(safe, TouchLayout.Interact);
            TouchButton switchBtn = MobileControlsKit.MakeButton(safe, TouchLayout.Switch);

            // 4. Player: add combat to the M1 character.
            GameObject player = GameObject.Find("Player");
            if (player == null) throw new System.InvalidOperationException("M1 Player not found");
            var rawInput = player.GetComponent<PlayerInputSource>();
            var actions = player.AddComponent<PlayerActionInput>();
            actions.Setup(combat, touch, attackBtn, blockBtn, interactBtn, switchBtn);
            var fighter = player.AddComponent<Fighter>();
            fighter.Setup(combat, unarmed, actions);
            fighter.TeamId = 0;
            var holder = player.AddComponent<WeaponHolder>();
            holder.Setup(fighter, actions, null);
            var qg = player.AddComponent<QingGongController>();
            qg.Setup(qingGong, actions, null);
            var link = player.AddComponent<CombatCharacter>();
            link.SetReferences(rawInput, qg);
            Animator playerAnimator = player.GetComponentInChildren<Animator>();
            if (playerAnimator == null) throw new System.InvalidOperationException("M1 player has no Animator (T-009 character missing)");
            playerAnimator.runtimeAnimatorController = fighterController;
            AddCombatVisuals(player, fighter, playerAnimator);
            MarkDirty(actions, fighter, holder, qg, link, playerAnimator);

            // 5. Bots.
            var tracked = new List<Fighter> { fighter };
            tracked.Add(CreateBot("Bot_De", new Vector3(-25f, 0.05f, -6f), botEasy, 1, movement, animCfg, fighterController, combat, unarmed));
            tracked.Add(CreateBot("Bot_Thuong", new Vector3(25f, 0.05f, -8f), botNormal, 2, movement, animCfg, fighterController, combat, unarmed));
            tracked.Add(CreateBot("Bot_Kho", new Vector3(0f, 0.05f, 26f), botHard, 3, movement, animCfg, fighterController, combat, unarmed));

            // 6. Weapon pickups (two near the player, the rest spread around the arena).
            var pickupRoot = new GameObject("WeaponPickups").transform;
            Vector3[] spots =
            {
                new Vector3(3f, 0f, -2f), new Vector3(-3f, 0f, -2f), new Vector3(6f, 0f, 4f),
                new Vector3(-6f, 0f, 4f), new Vector3(-25f, 0f, -2f), new Vector3(25f, 0f, -4f), new Vector3(4f, 0f, 26f),
            };
            for (int i = 0; i < spots.Length; i++)
                CreatePickup(pickupRoot, weapons[i % weapons.Count], spots[i], matWeapon);

            // 7. Respawn fallen fighters so the arena can be played continuously.
            var director = new GameObject("ArenaRespawner").AddComponent<ArenaRespawner>();
            director.Setup(tracked, 4f);
            EditorUtility.SetDirty(director);

            // 8. Presentation layer (T-091..T-094): HUD, hit feedback, button feedback, graphics options.
            AddPresentation(player, touch, attackBtn, blockBtn, interactBtn, switchBtn);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[M2SceneBuilder] Built {ScenePath}");
        }

        // ---------- Presentation ----------

        public const string SparkMaterialPath = "Assets/_Project/Art/Materials/FX_HitSpark.mat";

        private static void AddPresentation(GameObject player, TouchControls touch, TouchButton attack, TouchButton block,
            TouchButton interact, TouchButton switchWeapon)
        {
            var camGo = GameObject.FindWithTag("MainCamera");
            var orbit = camGo != null ? camGo.GetComponent<LacViet.CameraSystem.ThirdPersonCamera>() : null;
            GameObject sunGo = GameObject.Find("Sun");
            Light sun = sunGo != null ? sunGo.GetComponent<Light>() : null;
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/Inter-Regular.ttf");
            var rig = new GameObject("Presentation").AddComponent<LacViet.Presentation.PresentationRig>();
            rig.Setup(player, orbit, sun, touch, attack, block, interact, switchWeapon, EnsureSparkMaterial(), font);
            EditorUtility.SetDirty(rig);
        }

        /// <summary>Additive URP particle material for hit sparks (in-house fx_spark sprite).</summary>
        public static Material EnsureSparkMaterial()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) return null;
            var mat = AssetDatabase.LoadAssetAtPath<Material>(SparkMaterialPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "FX_HitSpark" };
                AssetDatabase.CreateAsset(mat, SparkMaterialPath);
            }
            mat.shader = shader;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MobileControlsKit.SpriteDir + "fx_spark.png");
            if (tex != null) mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            // Transparent + additive blend (URP particle shader keywords/properties).
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ---------- Bots & pickups ----------

        /// <summary>Fallback bot body when the Vietnamese costume prefabs are missing.</summary>
        public const string BotModelPath = ArtPaths.CharacterModels + "Superhero_Female_FullBody.fbx";

        /// <summary>T-085: bots wear the T-042/T-045 Vietnamese costumes (the player is the võ sĩ), cycled by bot index.</summary>
        public static readonly string[] BotCostumePaths =
        {
            "Assets/_Project/Prefabs/Characters/VN_Female_NuHiep.prefab",
            "Assets/_Project/Prefabs/Characters/VN_Male_TuongQuan.prefab",
            "Assets/_Project/Prefabs/Characters/VN_Female_NonLa.prefab",
        };

        public static string BotModelFor(int index)
        {
            string path = BotCostumePaths[((index % BotCostumePaths.Length) + BotCostumePaths.Length) % BotCostumePaths.Length];
            return AssetDatabase.LoadAssetAtPath<GameObject>(path) != null ? path : BotModelPath;
        }

        /// <summary>Hand-held model per WeaponType (index) and its visual length in metres. PLACEHOLDER: European
        /// Quaternius weapons (ASSET_REGISTER A-005) until Vietnamese weapon models exist.</summary>
        private static readonly (string file, float length)[] WeaponModels =
        {
            (null, 0f),               // Unarmed
            ("Sword.fbx", 0.95f),     // Kiếm
            ("Sword_2.fbx", 0.9f),    // Đao
            ("Spear.fbx", 2.0f),      // Thương
            ("Spear.fbx", 1.8f),      // Côn (placeholder)
            ("Dagger.fbx", 0.55f),    // Song đao (right hand only for now)
            ("Dagger_2.fbx", 0.4f),   // Quạt sắt (placeholder)
        };

        private static Fighter CreateBot(string name, Vector3 position, BotConfig botConfig, int index, MovementConfig movement,
            CharacterAnimationConfig animCfg, RuntimeAnimatorController controller, CombatConfig combat, WeaponConfig unarmed)
        {
            var go = new GameObject(name);
            go.transform.position = position;
            go.AddComponent<CharacterController>();
            var motor = go.AddComponent<CharacterMotor>();
            var fighter = go.AddComponent<Fighter>();
            var holder = go.AddComponent<WeaponHolder>();
            var bot = go.AddComponent<BotController>();
            var link = go.AddComponent<CombatCharacter>();

            motor.Setup(movement, bot, null); // world-relative movement
            fighter.Setup(combat, unarmed, bot);
            holder.Setup(fighter, bot, null);
            bot.Setup(botConfig, fighter, holder, index);
            link.SetReferences(bot, null);

            // Same rig, clips and controller as the player (T-009), no sheathed sword.
            Animator animator = M1SceneBuilder.BuildCharacterVisual(go.transform, movement, controller, BotModelFor(index), false);
            var locomotion = go.AddComponent<PlayerAnimatorBridge>();
            locomotion.Setup(motor, animator, animCfg);
            AddCombatVisuals(go, fighter, animator);

            MarkDirty(motor, fighter, holder, bot, link, locomotion);
            return fighter;
        }

        /// <summary>Combat animation bridge plus hand-held weapon models for one character.</summary>
        private static void AddCombatVisuals(GameObject character, Fighter fighter, Animator animator)
        {
            var bridge = character.AddComponent<FighterAnimatorBridge>();
            bridge.Setup(fighter, animator);

            Transform[] bones = animator.GetComponentsInChildren<Transform>(true);
            Transform hand = bones.FirstOrDefault(t => IsRightHand(t.name));
            var models = new GameObject[WeaponModels.Length];
            if (hand == null) Debug.LogWarning($"[M2SceneBuilder] {character.name}: right hand bone not found; no held weapons");
            else
            {
                for (int i = 0; i < WeaponModels.Length; i++)
                {
                    if (WeaponModels[i].file == null) continue;
                    GameObject m = InstantiateWeapon(WeaponModels[i].file, WeaponModels[i].length, hand);
                    if (m == null) continue;
                    m.name = "Held_" + (WeaponType)i;
                    m.SetActive(false);
                    models[i] = m;
                }
            }
            GameObject sheathed = bones.Select(t => t.gameObject).FirstOrDefault(g => g.name == "Sword_Sheathed");
            var held = character.AddComponent<HeldWeaponVisual>();
            held.Setup(fighter, models, sheathed);
            MarkDirty(bridge, held);
        }

        private static bool IsRightHand(string boneName)
        {
            string n = boneName.ToLowerInvariant();
            return n == "hand_r" || n == "hand.r" || n == "righthand";
        }

        /// <summary>
        /// Instantiates a Quaternius weapon under <paramref name="parent"/> scaled to <paramref name="length"/> metres.
        /// Under a hand bone the FBX's own pivot and axes are kept (the packs share Quaternius conventions).
        /// </summary>
        private static GameObject InstantiateWeapon(string file, float length, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ArtPaths.Weapons + "FBX/" + file);
            if (prefab == null) { Debug.LogWarning($"[M2SceneBuilder] weapon model missing: {file}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            foreach (var c in go.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                foreach (var r in rs) b.Encapsulate(r.bounds);
                float longest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (longest > 1e-3f) go.transform.localScale *= length / longest;
            }
            return go;
        }

        private static void CreatePickup(Transform parent, WeaponConfig weapon, Vector3 position, Material mat)
        {
            var go = new GameObject("Pickup_" + weapon.weaponId);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            int type = (int)weapon.type;
            GameObject model = type > 0 && type < WeaponModels.Length && WeaponModels[type].file != null
                ? InstantiateWeapon(WeaponModels[type].file, WeaponModels[type].length, go.transform) : null;
            if (model != null)
            {
                // Lay the weapon flat: rotate its longest axis onto the ground, then lift it to rest on the floor.
                var rs = model.GetComponentsInChildren<Renderer>();
                Bounds b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                if (b.size.y >= b.size.x && b.size.y >= b.size.z) model.transform.rotation = Quaternion.Euler(90f, 0f, 0f) * model.transform.rotation;
                b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                model.transform.position += new Vector3(position.x - b.center.x, position.y + 0.05f - b.min.y, position.z - b.center.z);
                model.name = "WeaponVisual";
            }
            else
            {
                // PLACEHOLDER visual (ASSET_REGISTER U-011): a bar whose length follows the weapon's reach.
                var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visual.name = "PH_WeaponVisual";
                Object.DestroyImmediate(visual.GetComponent<Collider>());
                visual.transform.SetParent(go.transform, false);
                visual.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                visual.transform.localScale = new Vector3(0.12f, 0.12f, Mathf.Max(0.6f, weapon.OpeningRange * 0.5f));
                visual.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }
            var pickup = go.AddComponent<WeaponPickup>();
            pickup.Setup(weapon, 0f);
            EditorUtility.SetDirty(pickup);
        }

        // ---------- Assets ----------

        private static T LoadOrCreate<T>(string path, System.Action<T> init) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            if (init != null) init(asset);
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
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void MarkDirty(params Object[] objects)
        {
            foreach (var o in objects) EditorUtility.SetDirty(o);
        }
    }
}
