using System.Collections;
using System.Linq;
using LacViet.Player;
using LacViet.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    /// <summary>
    /// Loads the real M3_HaLong scene and checks it in play: generated terrain without holes, player grounded,
    /// house walls and the play boundary stop a character, landmark names appear, foliage has wind, bots move.
    /// TC-M3-20..27 in TEST_PLAN.
    /// </summary>
    public sealed class M3MapPlayModeTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Maps/M3_HaLong.unity";
        private GameObject _probe;

        private static IEnumerator LoadMap()
        {
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync("M3_HaLong", LoadSceneMode.Single);
#endif
            yield return null;
            yield return new WaitForFixedUpdate();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (_probe != null) Object.Destroy(_probe);
            Scene empty = SceneManager.CreateScene("M3TestEmpty" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            Scene map = SceneManager.GetSceneByPath(ScenePath);
            if (map.IsValid() && map.isLoaded) yield return SceneManager.UnloadSceneAsync(map);
        }

        private static HaLongTerrain Terrain()
        {
            var t = Object.FindFirstObjectByType<HaLongTerrain>();
            Assert.IsNotNull(t, "scene must contain HaLongTerrain");
            return t;
        }

        [UnityTest] // TC-M3-20 terrain generated at load, no holes anywhere inside the boundary
        public IEnumerator Terrain_Generated_NoHolesInsideBoundary()
        {
            yield return LoadMap();
            HaLongTerrain terrain = Terrain();
            HaLongMapSettings s = terrain.Config.settings;
            Assert.AreEqual(s.ChunksPerSide * s.ChunksPerSide, terrain.ChunkCount);
            Debug.Log($"[M3] terrain {terrain.ChunkCount} chunks, {terrain.TriangleCount} tris, built in {terrain.LastBuildMilliseconds:F0} ms");
            Physics.SyncTransforms();
            float r = s.BoundaryRadius;
            int rays = 0, misses = 0;
            float lowest = -(s.wadeDepth + 0.2f);
            for (float z = -r; z <= r; z += 7f)
            for (float x = -r; x <= r; x += 7f)
            {
                if (x * x + z * z > r * r) continue;
                rays++;
                if (!Physics.Raycast(new Vector3(x, 300f, z), Vector3.down, out RaycastHit hit, 600f) || hit.point.y < lowest)
                {
                    misses++;
                    if (misses < 5) Debug.LogError($"[M3] hole at {x},{z}");
                }
            }
            Debug.Log($"[M3] {rays} downward rays inside the boundary, {misses} misses");
            Assert.AreEqual(0, misses);
            Assert.That(rays, Is.GreaterThan(15000));
        }

        [UnityTest] // TC-M3-21 player spawns grounded on dry land, camera follows
        public IEnumerator Player_SpawnsGrounded()
        {
            yield return LoadMap();
            GameObject player = GameObject.Find("Player");
            Assert.IsNotNull(player);
            var motor = player.GetComponent<CharacterMotor>();
            float end = Time.time + 2f;
            while (Time.time < end) yield return null;
            Assert.IsTrue(motor.IsGrounded, "player grounded");
            Assert.That(player.transform.position.y, Is.GreaterThan(0.5f), "on dry land");
            Assert.That(Vector3.Distance(Camera.main.transform.position, player.transform.position), Is.LessThan(10f));
        }

        /// <summary>Point on the generated ground (or the wading sea floor) plus a small clearance.</summary>
        private static Vector3 OnGround(Vector3 p)
        {
            HaLongHeightField field = Object.FindFirstObjectByType<HaLongTerrain>().Config.Field;
            return new Vector3(p.x, field.Height(p.x, p.z) + 0.3f, p.z);
        }

        private CharacterController Probe(Vector3 at)
        {
            _probe = new GameObject("Probe");
            _probe.transform.position = at;
            var cc = _probe.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.35f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.stepOffset = 0.35f;
            cc.slopeLimit = 45f;
            Physics.SyncTransforms();
            return cc;
        }

        private static IEnumerator Push(CharacterController cc, Vector3 dir, float speed, float seconds)
        {
            float vy = 0f;
            float end = Time.time + seconds;
            while (Time.time < end)
            {
                vy = cc.isGrounded ? -2f : vy - 20f * Time.deltaTime;
                cc.Move((dir * speed + Vector3.up * vy) * Time.deltaTime);
                yield return null;
            }
        }

        [UnityTest] // TC-M3-22 house walls block (approach every village house from behind)
        public IEnumerator HouseWalls_BlockCharacters()
        {
            yield return LoadMap();
            var houses = GameObject.Find("LangCo").GetComponentsInChildren<Transform>()
                .Where(t => t.name.StartsWith("House_NhaBaGian") && t.parent.name == "LangCo").ToList();
            Assert.That(houses.Count, Is.GreaterThanOrEqualTo(6));
            foreach (Transform house in houses)
            {
                Vector3 back = house.position - house.forward * 7f;
                CharacterController cc = Probe(OnGround(back));
                yield return Push(cc, house.forward, 6f, 2f);
                float localZ = house.InverseTransformPoint(cc.transform.position).z;
                Assert.That(localZ, Is.LessThan(-3.0f), $"{house.name}: character went through the back wall (z={localZ:F2})");
                Object.Destroy(_probe);
                _probe = null;
                yield return null;
            }
        }

        [UnityTest] // TC-M3-23 the front door of a house can be entered (interior reachable)
        public IEnumerator House_Interior_IsReachable()
        {
            yield return LoadMap();
            Transform house = GameObject.Find("LangCo").transform.Cast<Transform>()
                .First(t => t.name.StartsWith("House_NhaBaGian"));
            CharacterController cc = Probe(OnGround(house.position + house.forward * 7f));
            yield return Push(cc, -house.forward, 4f, 3f);
            Vector3 local = house.InverseTransformPoint(cc.transform.position);
            Assert.That(local.z, Is.LessThan(1.0f), $"should be inside the hall, local {local}");
            Assert.That(local.z, Is.GreaterThan(-3.0f), "but not through the back wall");
        }

        [UnityTest] // TC-M3-24 the invisible boundary keeps characters on the map
        public IEnumerator Boundary_StopsCharacters()
        {
            yield return LoadMap();
            float r = Terrain().Config.settings.BoundaryRadius;
            foreach (float startDeg in new[] { 0f, 135f, 250f })
            {
                // Skip directions where a shallow-water islet sits on the probe's path.
                float deg = startDeg;
                Vector3 dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                for (int k = 0; k < 40 && Physics.SphereCast(dir * (r - 30f) + Vector3.up * 1f, 0.5f, dir, out _, 26f); k++)
                {
                    deg += 7f;
                    dir = Quaternion.Euler(0f, deg, 0f) * Vector3.forward;
                }
                CharacterController cc = Probe(OnGround(dir * (r - 15f)));
                yield return Push(cc, dir, 9f, 4f);
                Vector3 p = cc.transform.position;
                Assert.That(new Vector2(p.x, p.z).magnitude, Is.LessThan(r + 1f), $"escaped at {deg}°: {p}");
                Object.Destroy(_probe);
                _probe = null;
            }
        }

        [UnityTest] // TC-M3-25 landmark name appears when the player arrives
        public IEnumerator LandmarkName_ShowsOnArrival()
        {
            yield return LoadMap();
            var toast = Object.FindFirstObjectByType<LandmarkToast>();
            Assert.IsNotNull(toast);
            Assert.That(toast.Entries.Count, Is.GreaterThanOrEqualTo(12));
            var motor = GameObject.Find("Player").GetComponent<CharacterMotor>();
            LandmarkEntry pagoda = toast.Entries.First(e => e.kind == LandmarkKind.Pagoda);
            motor.Teleport(OnGround(new Vector3(pagoda.center.x + 12f, 0f, pagoda.center.y + 12f)), 0f);
            float end = Time.time + 1.5f;
            while (Time.time < end && toast.CurrentText != pagoda.displayName) yield return null;
            Assert.AreEqual(pagoda.displayName, toast.CurrentText);
        }

        [UnityTest] // TC-M3-26 bamboo, rice and grass sway (wind enabled on their materials)
        public IEnumerator Foliage_HasWind()
        {
            yield return LoadMap();
            foreach (string group in new[] { "RungTre", "RuongLua", "Co" })
            {
                GameObject g = GameObject.Find(group);
                Assert.IsNotNull(g, group);
                Renderer r = g.GetComponentsInChildren<Renderer>().First();
                Material m = r.sharedMaterials.First(x => x != null && x.HasProperty("_WindStrength") && x.GetFloat("_WindStrength") > 0f);
                Assert.IsTrue(m.shader.isSupported, m.shader.name);
            }
        }

        [UnityTest] // TC-M3-27 bots do not stand still on the new map
        public IEnumerator Bots_Move_OnTheMap()
        {
            yield return LoadMap();
            var bots = new[] { "Bot_De", "Bot_Thuong", "Bot_Kho" }.Select(GameObject.Find).Where(b => b != null).ToList();
            Assert.That(bots.Count, Is.EqualTo(3));
            var start = bots.Select(b => b.transform.position).ToList();
            float end = Time.time + 8f;
            while (Time.time < end) yield return null;
            for (int i = 0; i < bots.Count; i++)
            {
                float moved = Vector3.Distance(start[i], bots[i].transform.position);
                Debug.Log($"[M3] {bots[i].name} moved {moved:F1} m");
                Assert.That(moved, Is.GreaterThan(2f), bots[i].name + " stood still");
                Assert.That(bots[i].transform.position.y, Is.GreaterThan(-2f), bots[i].name + " fell");
            }
        }
    }
}
