using System.Collections;
using System.Linq;
using LacViet.Combat;
using LacViet.Minimap;
using LacViet.Player;
using LacViet.Progression;
using LacViet.Survival;
using LacViet.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    /// <summary>
    /// T-090..T-094 in play: the Sinh Tử match scene is the big Hạ Long map (not the 80 m arena), the minimap shows
    /// markers and a route to the escape landing, the big map lets you pick a landmark, far terrain is hidden.
    /// Uses an in-memory save so the developer's real progress is never touched. TC-MAP-20..26 in TEST_PLAN.
    /// </summary>
    public sealed class SinhTuMapPlayModeTests
    {
        private const string ArenaPath = "Assets/_Project/Scenes/Survival/SinhTu_Arena.unity";
        private const string MapPath = "Assets/_Project/Scenes/Maps/M3_HaLong.unity";
        private const string ProgressionPath = "Assets/_Project/Config/Survival/ProgressionConfig.asset";
        private string _loaded;

        private IEnumerator Load(string path)
        {
            _loaded = path;
#if UNITY_EDITOR
            var cfg = UnityEditor.AssetDatabase.LoadAssetAtPath<ProgressionConfig>(ProgressionPath);
            if (cfg != null) SurvivalGame.Use(new ProgressionService(cfg, new MemoryProfileStore()));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
                path, new LoadSceneParameters(LoadSceneMode.Single));
#else
            yield return SceneManager.LoadSceneAsync(System.IO.Path.GetFileNameWithoutExtension(path), LoadSceneMode.Single);
#endif
            yield return null;
            yield return new WaitForFixedUpdate();
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Scene empty = SceneManager.CreateScene("MapTestEmpty" + Time.frameCount);
            SceneManager.SetActiveScene(empty);
            Scene s = SceneManager.GetSceneByPath(_loaded);
            if (s.IsValid() && s.isLoaded) yield return SceneManager.UnloadSceneAsync(s);
            SurvivalGame.Clear();
        }

        [UnityTest] // TC-MAP-20 the match happens on the big map, with everything spread over it
        public IEnumerator Arena_IsTheHaLongMap()
        {
            yield return Load(ArenaPath);
            var terrain = Object.FindFirstObjectByType<HaLongTerrain>();
            Assert.IsNotNull(terrain, "Sinh Tử arena must be built on the Hạ Long terrain");
            HaLongMapSettings s = terrain.Config.settings;
            Assert.AreEqual(s.ChunksPerSide * s.ChunksPerSide, terrain.ChunkCount);
            Assert.IsNull(GameObject.Find("Arena"), "the 80 m test arena geometry must be gone");
            var session = Object.FindFirstObjectByType<MatchSession>();
            Assert.IsNotNull(session);
            Assert.AreEqual(MatchPhase.Playing, session.Phase);
            Vector3 boat = session.Extraction.transform.position;
            Vector3 player = session.Player.transform.position;
            Assert.That(Vector3.Distance(boat, player), Is.GreaterThan(300f), "escape is a real trek");
            float far = 0f;
            foreach (var m in MinimapMarker.Active)
                far = Mathf.Max(far, new Vector2(m.Position.x, m.Position.z).magnitude);
            Assert.That(far, Is.GreaterThan(300f), "markers spread across the island");
            Assert.That(Object.FindObjectsByType<LacViet.AI.BotController>(FindObjectsSortMode.None).Length, Is.EqualTo(6));
        }

        [UnityTest] // TC-MAP-21 player and beasts stand on the ground after spawn
        public IEnumerator Actors_SpawnGrounded()
        {
            yield return Load(ArenaPath);
            float end = Time.time + 2f;
            while (Time.time < end) yield return null;
            var motors = Object.FindObjectsByType<CharacterMotor>(FindObjectsSortMode.None);
            Assert.That(motors.Length, Is.GreaterThanOrEqualTo(15));
            HaLongHeightField field = Object.FindFirstObjectByType<HaLongTerrain>().Config.Field;
            foreach (CharacterMotor m in motors)
            {
                Vector3 p = m.transform.position;
                float ground = field.Height(p.x, p.z);
                Assert.That(p.y, Is.GreaterThan(ground - 0.6f), $"{m.name} fell through at {p}");
                Assert.That(p.y, Is.LessThan(ground + 3f), $"{m.name} floating at {p}");
            }
        }

        [UnityTest] // TC-MAP-22 minimap routes to the escape landing from the start
        public IEnumerator Minimap_RoutesToLanding()
        {
            yield return Load(ArenaPath);
            var minimap = Object.FindFirstObjectByType<MinimapController>();
            Assert.IsNotNull(minimap);
            yield return null;
            Assert.IsNotNull(minimap.Target);
            Assert.AreEqual(MinimapMarkerKind.Objective, minimap.Target.Kind);
            Assert.IsTrue(minimap.Guide.HasTarget);
            Assert.That(minimap.Guide.Route.Count, Is.GreaterThan(3));
            Assert.That(minimap.Guide.RemainingDistance, Is.GreaterThan(300f));
            Assert.That(minimap.VisibleRouteDots, Is.GreaterThan(5), "dotted route visible on the minimap");
            Assert.That(minimap.VisibleIconCount, Is.GreaterThan(0), "at least the target is pinned on the minimap");
            StringAssert.Contains("Bến thoát hiểm", minimap.GuideText);
            StringAssert.EndsWith(" m", minimap.GuideText);
            Debug.Log($"[MAP] guide: {minimap.GuideText}, route {minimap.Guide.Route.Count} pts, {minimap.VisibleIconCount} icons");
        }

        [UnityTest] // TC-MAP-23 walking along the route brings the player closer
        public IEnumerator Route_GetsShorterWhenFollowed()
        {
            yield return Load(ArenaPath);
            var minimap = Object.FindFirstObjectByType<MinimapController>();
            yield return null;
            float before = minimap.Guide.RemainingDistance;
            var motor = GameObject.Find("Player").GetComponent<CharacterMotor>();
            HaLongHeightField field = Object.FindFirstObjectByType<HaLongTerrain>().Config.Field;
            for (int hop = 0; hop < 8; hop++)
            {
                MapPoint next = minimap.Guide.NextWaypoint;
                MapPoint p = new MapPoint(motor.transform.position.x, motor.transform.position.z);
                MapPoint step = p + (next - p).Normalized * 12f;
                motor.Teleport(new Vector3(step.x, field.Height(step.x, step.z) + 0.2f, step.z), 0f);
                yield return new WaitForSeconds(0.2f);
            }
            Assert.That(minimap.Guide.RemainingDistance, Is.LessThan(before - 60f), $"{before} → {minimap.Guide.RemainingDistance}");
        }

        [UnityTest] // TC-MAP-24 big map opens, picking a landmark routes there, main objective button routes back
        public IEnumerator BigMap_PickLandmark()
        {
            yield return Load(ArenaPath);
            var minimap = Object.FindFirstObjectByType<MinimapController>();
            yield return null;
            minimap.OpenBigMap();
            yield return null;
            Assert.IsTrue(minimap.BigMapOpen);
            MinimapMarker pagoda = MinimapMarker.Active.First(m => m.Id == "chua_lien_tri");
            minimap.SetTarget(pagoda);
            minimap.CloseBigMap();
            yield return null;
            Assert.IsFalse(minimap.BigMapOpen);
            Assert.AreEqual(pagoda, minimap.Target);
            StringAssert.Contains("Chùa Liên Trì", minimap.GuideText);
            minimap.ResetToDefaultTarget();
            yield return null;
            Assert.AreEqual(MinimapMarkerKind.Objective, minimap.Target.Kind);
        }

        [UnityTest] // TC-MAP-25 far terrain chunks are not drawn; phone view distance shrinks the fog
        public IEnumerator FarTerrain_IsCulled_AndMobileViewShrinks()
        {
            yield return Load(ArenaPath);
            var terrain = Object.FindFirstObjectByType<HaLongTerrain>();
            terrain.Cull(new Vector3(-600f, 0f, -600f));
            Assert.That(terrain.VisibleChunkCount, Is.LessThan(terrain.ChunkCount), "corner view must hide far chunks");
            Assert.That(terrain.VisibleChunkCount, Is.GreaterThan(0));
            float fogBefore = RenderSettings.fogEndDistance;
            var view = Object.FindFirstObjectByType<MobileViewDistance>();
            Assert.IsNotNull(view);
            view.Apply();
            Assert.That(RenderSettings.fogEndDistance, Is.LessThan(fogBefore));
            terrain.Cull(Camera.main.transform.position);
            Debug.Log($"[MAP] phone view: fog {RenderSettings.fogEndDistance:F0} m, {terrain.VisibleChunkCount}/{terrain.ChunkCount} chunks drawn");
        }

        [UnityTest] // TC-MAP-26 the M3 map scene has the minimap with all landmarks and no forced route
        public IEnumerator MapScene_HasMinimapWithLandmarks()
        {
            yield return Load(MapPath);
            var minimap = Object.FindFirstObjectByType<MinimapController>();
            Assert.IsNotNull(minimap);
            int landmarks = MinimapMarker.Active.Count(m => m.Kind == MinimapMarkerKind.Landmark);
            Assert.That(landmarks, Is.GreaterThanOrEqualTo(12));
            Assert.IsFalse(minimap.Guide.HasTarget);
            MinimapMarker peak = MinimapMarker.Active.First(m => m.Id == "dinh_bai_tho");
            minimap.SetTarget(peak);
            yield return null;
            Assert.IsTrue(minimap.Guide.HasTarget);
            Assert.That(minimap.Guide.RemainingDistance, Is.GreaterThan(100f));
        }
    }
}
