using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    public class CameraPlayModeTests
    {
        private TestWorld _w;

        [SetUp]
        public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        private static bool OverlapsWorld(Vector3 pos, float radius, Transform ignore)
        {
            foreach (var c in Physics.OverlapSphere(pos, radius, ~0, QueryTriggerInteraction.Ignore))
                if (!c.transform.IsChildOf(ignore)) return true;
            return false;
        }

        [UnityTest] // TC-M1-08
        public IEnumerator Camera_NeverInsideGeometry_RotatingInCorner()
        {
            _w.Ground();
            // Player backed into a corner with a low beam overhead.
            _w.Box("WallBack", new Vector3(0f, 2f, -0.9f), new Vector3(8f, 4f, 0.5f));
            _w.Box("WallSide", new Vector3(0.9f, 2f, 0f), new Vector3(0.5f, 4f, 8f));
            _w.Box("Beam", new Vector3(0f, 2.6f, 2f), new Vector3(8f, 0.3f, 0.6f));
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            _w.Settle();

            var cam = _w.SpawnCamera(m.transform, out var cfg);
            int samples = 0;
            for (int i = 0; i < 400; i++)
            {
                // 100 full-speed steps per revolution, pitch sweeping up and down.
                float pitchDelta = Mathf.Sin(i * 0.15f) * 6f;
                cam.Tick(new Vector2(3.6f, pitchDelta), TestWorld.Dt);
                Vector3 p = cam.transform.position;
                Assert.IsFalse(OverlapsWorld(p, 0.1f, m.transform), $"step {i}: camera inside geometry at {p}");
                Assert.That(cam.Pitch, Is.InRange(cfg.minPitch, cfg.maxPitch));
                samples++;
            }
            Assert.AreEqual(400, samples);
        }

        [UnityTest]
        public IEnumerator Camera_UnobstructedKeepsFullDistance()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            _w.Settle();
            var cam = _w.SpawnCamera(m.transform, out var cfg);
            cam.SetAngles(0f, 10f);
            for (int i = 0; i < 60; i++) cam.Tick(Vector2.zero, TestWorld.Dt);
            float wanted = new Vector3(cfg.shoulderOffset, 0f, cfg.distance).magnitude;
            Assert.That(cam.CurrentDistance, Is.EqualTo(wanted).Within(0.01f));
        }

        [UnityTest] // TC-M1-08
        public IEnumerator Camera_PitchIsClamped()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            var cam = _w.SpawnCamera(m.transform, out var cfg);

            cam.Tick(new Vector2(0f, 1000f), TestWorld.Dt); // look far up
            Assert.AreEqual(cfg.minPitch, cam.Pitch, 1e-3f);
            cam.Tick(new Vector2(0f, -1000f), TestWorld.Dt); // look far down
            Assert.AreEqual(cfg.maxPitch, cam.Pitch, 1e-3f);
        }

        [UnityTest]
        public IEnumerator Camera_FullRevolution_ReturnsToStartYaw()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            var cam = _w.SpawnCamera(m.transform, out _);
            float start = cam.Yaw;
            for (int i = 0; i < 100; i++) cam.Tick(new Vector2(3.6f, 0f), TestWorld.Dt);
            Assert.That(Mathf.Abs(Mathf.DeltaAngle(start, cam.Yaw)), Is.LessThan(0.01f));
        }
    }
}
