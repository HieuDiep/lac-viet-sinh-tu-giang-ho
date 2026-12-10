using System.Collections.Generic;
using System.IO;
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

            var matBot = LoadOrCreateMaterial("PH_Bot", new Color(0.70f, 0.18f, 0.15f));
            var matWeapon = LoadOrCreateMaterial("PH_Weapon", new Color(0.85f, 0.75f, 0.35f));

            // 3. Touch buttons for combat (live under the M1 SafeArea, so they hide/show with the other touch controls).
            GameObject touchGo = GameObject.Find("TouchControls");
            TouchControls touch = touchGo != null ? touchGo.GetComponent<TouchControls>() : null;
            RectTransform safe = touchGo != null ? touchGo.transform.Find("SafeArea") as RectTransform : null;
            if (touch == null || safe == null) throw new System.InvalidOperationException("M1 touch controls not found");
            Sprite circle = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            // Inter has Vietnamese glyphs (ASSET_REGISTER A-006); built-in LegacyRuntime.ttf does not.
            Font font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/Inter-Regular.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            TouchButton attackBtn = MakeButton(safe, "AttackButton", "Đánh", new Vector2(-600f, 170f), 180f, circle, font);
            TouchButton blockBtn = MakeButton(safe, "BlockButton", "Đỡ", new Vector2(-400f, 330f), 140f, circle, font);
            TouchButton interactBtn = MakeButton(safe, "InteractButton", "Nhặt", new Vector2(-620f, 400f), 110f, circle, font);
            TouchButton switchBtn = MakeButton(safe, "SwitchButton", "Đổi", new Vector2(-150f, 560f), 110f, circle, font);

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
            AddDebugVisual(player, fighter, new Color(0.15f, 0.35f, 0.70f));
            MarkDirty(actions, fighter, holder, qg, link);

            // 5. Bots.
            var tracked = new List<Fighter> { fighter };
            tracked.Add(CreateBot("Bot_De", new Vector3(-25f, 0.05f, -6f), botEasy, 1, movement, combat, unarmed, matBot));
            tracked.Add(CreateBot("Bot_Thuong", new Vector3(25f, 0.05f, -8f), botNormal, 2, movement, combat, unarmed, matBot));
            tracked.Add(CreateBot("Bot_Kho", new Vector3(0f, 0.05f, 26f), botHard, 3, movement, combat, unarmed, matBot));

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

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[M2SceneBuilder] Built {ScenePath}");
        }

        // ---------- Bots & pickups ----------

        private static Fighter CreateBot(string name, Vector3 position, BotConfig botConfig, int index, MovementConfig movement,
            CombatConfig combat, WeaponConfig unarmed, Material mat)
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

            // PLACEHOLDER body (ASSET_REGISTER A-001).
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "PH_Body";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(go.transform, false);
            body.transform.localPosition = new Vector3(0f, movement.height / 2f, 0f);
            body.transform.localScale = new Vector3(movement.radius * 2f, movement.height / 2f, movement.radius * 2f);
            body.GetComponent<MeshRenderer>().sharedMaterial = mat;

            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "PH_Facing";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(go.transform, false);
            nose.transform.localPosition = new Vector3(0f, movement.height * 0.8f, movement.radius);
            nose.transform.localScale = new Vector3(0.2f, 0.12f, 0.25f);
            nose.GetComponent<MeshRenderer>().sharedMaterial = mat;

            AddDebugVisual(go, fighter, new Color(0.70f, 0.18f, 0.15f));
            MarkDirty(motor, fighter, holder, bot, link);
            return fighter;
        }

        private static void AddDebugVisual(GameObject character, Fighter fighter, Color color)
        {
            var renderers = new List<Renderer>();
            foreach (var r in character.GetComponentsInChildren<MeshRenderer>()) renderers.Add(r);
            var visual = character.AddComponent<FighterDebugVisual>();
            visual.Setup(fighter, renderers.ToArray(), color);
            EditorUtility.SetDirty(visual);
        }

        private static void CreatePickup(Transform parent, WeaponConfig weapon, Vector3 position, Material mat)
        {
            var go = new GameObject("Pickup_" + weapon.weaponId);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            // PLACEHOLDER visual (ASSET_REGISTER A-007): a bar whose length follows the weapon's reach.
            var visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
            visual.name = "PH_WeaponVisual";
            Object.DestroyImmediate(visual.GetComponent<Collider>());
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.15f, 0f);
            visual.transform.localScale = new Vector3(0.12f, 0.12f, Mathf.Max(0.6f, weapon.OpeningRange * 0.5f));
            visual.GetComponent<MeshRenderer>().sharedMaterial = mat;
            var pickup = go.AddComponent<WeaponPickup>();
            pickup.Setup(weapon, 0f);
            EditorUtility.SetDirty(pickup);
        }

        // ---------- Touch UI ----------

        private static TouchButton MakeButton(RectTransform parent, string name, string label, Vector2 fromBottomRight,
            float size, Sprite sprite, Font font)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(size, size);
            rt.anchoredPosition = fromBottomRight;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            var button = go.AddComponent<TouchButton>();
            button.Setup(img);

            var textGo = new GameObject("Label", typeof(RectTransform));
            var textRt = (RectTransform)textGo.transform;
            textRt.SetParent(rt, false);
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            var text = textGo.AddComponent<Text>();
            text.text = label;
            text.font = font;
            text.fontSize = Mathf.RoundToInt(size * 0.22f);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false;
            return button;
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
