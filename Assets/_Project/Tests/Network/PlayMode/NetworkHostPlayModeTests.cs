using System.Collections;
using LacViet.Network;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    /// <summary>
    /// TC-M5-10..12: a real Netcode host (UnityTransport on loopback) running the NetPlayer prefab built by
    /// MPSceneBuilder. Input reaches the character only through NetworkInputSource frames, and movement, hits and
    /// health are computed by the server. Needs LacViet/Build Multiplayer Scene to have run (CI does it first).
    /// </summary>
    public sealed class NetworkHostPlayModeTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Network/NetPlayer.prefab";

        private GameObject _ground;
        private GameObject _managerGo;
        private NetworkManager _manager;
        private NetInputCollector _hostInput;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            GameObject prefab = null;
#if UNITY_EDITOR
            prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
#endif
            Assert.IsNotNull(prefab, "NetPlayer prefab missing: run LacViet/Build Multiplayer Scene first");

            _ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _ground.name = "TestGround";
            _ground.transform.localScale = new Vector3(80f, 1f, 80f);
            _ground.transform.position = new Vector3(0f, -0.5f, 0f);

            _managerGo = new GameObject("TestNetworkManager");
            _manager = _managerGo.AddComponent<NetworkManager>();
            var transport = _managerGo.AddComponent<UnityTransport>();
            _manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = transport,
                PlayerPrefab = prefab,
                ConnectionApproval = false,
                TickRate = 30,
            };
            transport.SetConnectionData("127.0.0.1", 7791, "127.0.0.1");
            Assert.IsTrue(_manager.StartHost(), "StartHost failed");

            for (int i = 0; i < 60 && NetworkPlayer.Local == null; i++) yield return null;
            Assert.IsNotNull(NetworkPlayer.Local, "host player was not spawned");

            _hostInput = new NetInputCollector();
            NetworkPlayer.Local.Input.Submit(_hostInput.NextFrame()); // baseline frame
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_manager != null && _manager.IsListening) _manager.Shutdown();
            yield return null;
            if (_managerGo != null) Object.Destroy(_managerGo);
            if (_ground != null) Object.Destroy(_ground);
            foreach (NetworkPlayer p in Object.FindObjectsByType<NetworkPlayer>(FindObjectsSortMode.None)) Object.Destroy(p.gameObject);
            yield return null;
        }

        private IEnumerator Drive(NetworkPlayer p, NetInputCollector c, float seconds)
        {
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                p.Input.Submit(c.NextFrame());
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ServerMovesCharacterFromNetworkInput()
        {
            NetworkPlayer me = NetworkPlayer.Local;
            Vector3 start = me.transform.position;
            _hostInput.Move = new Vector2(0f, 1f); // forward relative to view yaw 0 → +Z
            yield return Drive(me, _hostInput, 1.0f);
            _hostInput.Move = Vector2.zero;
            yield return Drive(me, _hostInput, 0.1f);

            Vector3 moved = me.transform.position - start;
            Assert.Greater(moved.z, 2f, $"server did not move the character forward: {moved}");
            Assert.Less(Mathf.Abs(moved.x), 0.5f);
        }

        [UnityTest]
        public IEnumerator ServerResolvesHitAndReplicatesHealth()
        {
            NetworkPlayer me = NetworkPlayer.Local;

            // A second, server-owned fighter standing in front of the host player.
            GameObject victimGo = Object.Instantiate(_manager.NetworkConfig.PlayerPrefab,
                me.transform.position + me.transform.forward * 1.3f, Quaternion.LookRotation(-me.transform.forward));
            victimGo.GetComponent<NetworkObject>().Spawn();
            var victim = victimGo.GetComponent<NetworkPlayer>();
            var victimInput = new NetInputCollector();
            victim.Input.Submit(victimInput.NextFrame());
            yield return Drive(me, _hostInput, 0.3f);

            float before = victim.Health;
            Assert.Greater(before, 0f);

            _hostInput.AddPresses(false, false, true, false, false); // one light attack
            yield return Drive(me, _hostInput, 1.5f);

            Assert.Less(victim.Fighter.Health.Current, victim.Fighter.Health.Max, "server-side hit did not land");
            Assert.Less(victim.Health, before, "health NetworkVariable was not updated");
        }

        [UnityTest]
        public IEnumerator SwitchPressCyclesLoadoutWeapon()
        {
            NetworkPlayer me = NetworkPlayer.Local;
            int first = me.WeaponIndex;
            Assert.GreaterOrEqual(first, 0, "loadout empty: NetworkMatchConfig.loadout must list weapons");
            _hostInput.AddPresses(false, false, false, false, true);
            yield return Drive(me, _hostInput, 0.3f);
            Assert.AreNotEqual(first, me.WeaponIndex);
            Assert.AreEqual(me.Weapon, me.Fighter.Weapon);
        }
    }
}
