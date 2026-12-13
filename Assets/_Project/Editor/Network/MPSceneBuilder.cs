using System.IO;
using LacViet.CameraSystem;
using LacViet.Combat;
using LacViet.Gameplay;
using LacViet.Input;
using LacViet.Network;
using LacViet.Player;
using LacViet.Weapons;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LacViet.EditorTools
{
    /// <summary>
    /// Builds the multiplayer test arena (T-071) from the M2 combat arena: removes the offline bots/pickups/respawner,
    /// turns the M2 player into the networked prefab <c>NetPlayer</c> (server-simulated, see ADR-070), keeps the
    /// local input devices + camera on a separate <c>LocalInput</c> object, and adds NetworkManager + menu/HUD.
    /// Menu: LacViet/Build Multiplayer Scene. Batchmode: -executeMethod LacViet.EditorTools.MPSceneBuilder.BuildFromCommandLine
    /// The M2 scene file itself is never modified (the result is saved under a new path).
    /// </summary>
    public static class MPSceneBuilder
    {
        public const string ScenePath = "Assets/_Project/Scenes/Test/MP_Arena.unity";
        public const string PrefabPath = "Assets/_Project/Prefabs/Network/NetPlayer.prefab";
        public const string ConfigPath = "Assets/_Project/Config/Network/NetworkMatchConfig.asset";
        public const string PrefabListPath = "Assets/_Project/Config/Network/NetworkPrefabs.asset";
        private const string WeaponDir = "Assets/_Project/Config/Weapons";
        private const string UiFontPath = "Assets/_Project/Art/Fonts/Inter-Regular.ttf";

        [MenuItem("LacViet/Build Multiplayer Scene")]
        public static void BuildFromMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Build();
        }

        /// <summary>Batchmode entry point; run with -quit (see M2SceneBuilder about not calling Exit).</summary>
        public static void BuildFromCommandLine() => Build();

        public static void Build()
        {
            if (!File.Exists(M2SceneBuilder.ScenePath)) M2SceneBuilder.Build();
            Scene scene = EditorSceneManager.OpenScene(M2SceneBuilder.ScenePath, OpenSceneMode.Single);

            // 1. Offline-only content.
            foreach (string n in new[] { "Bot_De", "Bot_Thuong", "Bot_Kho", "ArenaRespawner", "WeaponPickups" })
            {
                GameObject go = GameObject.Find(n);
                if (go != null) Object.DestroyImmediate(go);
            }
            // No pickups in this mode yet (loot is M4): hide the pick-up button instead of leaving a dead button.
            GameObject interact = GameObject.Find("InteractButton");
            if (interact != null) interact.SetActive(false);

            GameObject player = GameObject.Find("Player");
            if (player == null) throw new System.InvalidOperationException("M2 Player not found in " + M2SceneBuilder.ScenePath);

            // 2. Config.
            EnsureFolder(Path.GetDirectoryName(ConfigPath).Replace('\\', '/'));
            EnsureFolder(Path.GetDirectoryName(PrefabPath).Replace('\\', '/'));
            NetworkMatchConfig config = AssetDatabase.LoadAssetAtPath<NetworkMatchConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<NetworkMatchConfig>();
                config.loadout = new[]
                {
                    AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponDir}/W_Kiem.asset"),
                    AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponDir}/W_Dao.asset"),
                    AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponDir}/W_Thuong.asset"),
                    AssetDatabase.LoadAssetAtPath<WeaponConfig>($"{WeaponDir}/W_Con.asset"),
                };
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            // Spawn points for the M1/M2 arena: open ground south of the thin test wall (z = 8, |x| < 4), clear lines between
            // every pair. The first LAN test spawned a player at (0, 10), behind that wall, so the two could never reach each other.
            config.spawnPoints = new[]
            {
                new Vector3(-8f, 0.1f, -4f), new Vector3(8f, 0.1f, 2f), new Vector3(8f, 0.1f, -4f), new Vector3(-8f, 0.1f, 2f),
            };
            EditorUtility.SetDirty(config);

            // 3. Local input devices + camera stay in the scene, separate from any character.
            var localGo = new GameObject("LocalInput");
            var moveInput = localGo.AddComponent<PlayerInputSource>();
            EditorUtility.CopySerialized(player.GetComponent<PlayerInputSource>(), moveInput);
            var actionInput = localGo.AddComponent<PlayerActionInput>();
            EditorUtility.CopySerialized(player.GetComponent<PlayerActionInput>(), actionInput);
            ThirdPersonCamera cam = Object.FindFirstObjectByType<ThirdPersonCamera>();
            if (cam == null) throw new System.InvalidOperationException("ThirdPersonCamera not found");
            cam.Setup(cam.Config, null, moveInput);
            var rig = localGo.AddComponent<LocalInputRig>();
            rig.Setup(moveInput, actionInput, cam, config);

            // 4. Networked character prefab from the M2 player.
            GameObject prefab = BuildPlayerPrefab(player, config);
            Object.DestroyImmediate(player);

            // 5. NetworkManager + bootstrap + UI.
            var prefabList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
            if (prefabList == null)
            {
                prefabList = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(prefabList, PrefabListPath);
            }
            if (!prefabList.Contains(prefab)) prefabList.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(prefabList);

            var nmGo = new GameObject("NetworkManager");
            var nm = nmGo.AddComponent<NetworkManager>();
            var transport = nmGo.AddComponent<UnityTransport>();
            if (nm.NetworkConfig == null) nm.NetworkConfig = new NetworkConfig();
            nm.NetworkConfig.NetworkTransport = transport;
            nm.NetworkConfig.PlayerPrefab = prefab;
            nm.NetworkConfig.ConnectionApproval = true;
            nm.NetworkConfig.TickRate = (uint)config.tickRate;
            if (!nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Contains(prefabList))
                nm.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabList);
            var bootstrap = nmGo.AddComponent<MultiplayerBootstrap>();
            bootstrap.Setup(nm, config, rig);

            var uiGo = new GameObject("MultiplayerUI");
            var ui = uiGo.AddComponent<MultiplayerUI>();
            Font font = AssetDatabase.LoadAssetAtPath<Font>(UiFontPath);
            ui.Setup(bootstrap, rig, font);

            MarkDirty(moveInput, actionInput, cam, rig, nm, transport, bootstrap, ui);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[MPSceneBuilder] Built {ScenePath} and {PrefabPath}");
        }

        private static GameObject BuildPlayerPrefab(GameObject scenePlayer, NetworkMatchConfig config)
        {
            GameObject net = Object.Instantiate(scenePlayer);
            net.name = "NetPlayer";
            net.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);

            // Input devices never live on a networked character; the server feeds it from client frames.
            DestroyIfPresent<PlayerActionInput>(net);
            DestroyIfPresent<PlayerInputSource>(net);
            DestroyIfPresent<WeaponHolder>(net); // weapons come from the match loadout (no pickups yet)

            var view = new GameObject("NetView").transform;
            view.SetParent(net.transform, false);
            var netInput = net.AddComponent<NetworkInputSource>();
            netInput.Setup(view);

            var motor = net.GetComponent<CharacterMotor>();
            motor.Setup(motor.Config, netInput, view);
            var fighter = net.GetComponent<Fighter>();
            fighter.Setup(fighter.Config, fighter.UnarmedWeapon, netInput);
            fighter.TeamId = -1; // free for all
            var qingGong = net.GetComponent<QingGongController>();
            if (qingGong != null) qingGong.Setup(qingGong.Config, netInput, null);
            var link = net.GetComponent<CombatCharacter>();
            link.SetReferences(netInput, qingGong);

            net.AddComponent<NetworkObject>();
            var nt = net.AddComponent<NetworkTransform>();
            nt.SyncRotAngleX = false;
            nt.SyncRotAngleZ = false;
            nt.SyncScaleX = nt.SyncScaleY = nt.SyncScaleZ = false;
            nt.Interpolate = true;

            Animator animator = net.GetComponentInChildren<Animator>();
            var na = net.AddComponent<NetworkAnimator>();
            na.Animator = animator;

            var np = net.AddComponent<NetworkPlayer>();
            np.Setup(config, netInput, motor, fighter, qingGong, link, net.GetComponent<PlayerAnimatorBridge>(),
                net.GetComponent<FighterAnimatorBridge>(), nt, animator);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(net, PrefabPath);
            Object.DestroyImmediate(net);
            return prefab;
        }

        private static void DestroyIfPresent<T>(GameObject go) where T : Component
        {
            T c = go.GetComponent<T>();
            if (c != null) Object.DestroyImmediate(c);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void MarkDirty(params Object[] objects)
        {
            foreach (var o in objects) EditorUtility.SetDirty(o);
        }
    }
}
