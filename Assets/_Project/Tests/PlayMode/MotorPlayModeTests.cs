using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    public class MotorPlayModeTests
    {
        private TestWorld _w;

        [SetUp]
        public void SetUp() => _w = new TestWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        private static float Horizontal(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        [UnityTest] // TC-M1-01
        public IEnumerator Walk_ReachesConfiguredSpeed()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, -20f));
            yield return null;
            _w.Settle();

            _w.Input.Move = Vector2.up;
            _w.StepSeconds(1.5f);
            Vector3 a = m.transform.position;
            _w.Step(30);
            float speed = Horizontal(m.transform.position - a) / (30 * TestWorld.Dt);

            Assert.That(speed, Is.EqualTo(_w.Config.walkSpeed).Within(_w.Config.walkSpeed * 0.05f));
            Assert.IsTrue(m.IsGrounded);
        }

        [UnityTest] // TC-M1-01
        public IEnumerator Sprint_ReachesConfiguredSpeed()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, -20f));
            yield return null;
            _w.Settle();

            _w.Input.Move = Vector2.up;
            _w.Input.SprintHeld = true;
            _w.StepSeconds(1.5f);
            Vector3 a = m.transform.position;
            _w.Step(30);
            float speed = Horizontal(m.transform.position - a) / (30 * TestWorld.Dt);

            Assert.That(speed, Is.EqualTo(_w.Config.sprintSpeed).Within(_w.Config.sprintSpeed * 0.05f));
        }

        [UnityTest] // TC-M1-02
        public IEnumerator Jump_ReachesConfiguredHeightAndLands()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            _w.Settle();
            Assert.IsTrue(m.IsGrounded, "should start grounded");

            float y0 = m.transform.position.y;
            float maxY = y0;
            _w.TapJump();
            for (int i = 0; i < 120; i++)
            {
                _w.Step(1);
                maxY = Mathf.Max(maxY, m.transform.position.y);
            }

            float h = _w.Config.jumpHeight;
            Assert.That(maxY - y0, Is.EqualTo(h).Within(h * 0.05f));
            Assert.IsTrue(m.IsGrounded, "should land again");
            Assert.That(m.transform.position.y, Is.EqualTo(y0).Within(0.05f));
        }

        [UnityTest] // TC-M1-02
        public IEnumerator Jump_CannotJumpAgainMidAir()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            _w.Settle();

            float y0 = m.transform.position.y;
            float maxY = y0;
            _w.TapJump();
            for (int i = 0; i < 120; i++)
            {
                if (i == 20 || i == 30) _w.TapJump(); else _w.Step(1); // spam jump mid-air
                maxY = Mathf.Max(maxY, m.transform.position.y);
            }
            Assert.That(maxY - y0, Is.LessThan(_w.Config.jumpHeight * 1.05f));
        }

        [UnityTest] // TC-M1-03
        public IEnumerator Jump_CoyoteTimeOffLedge()
        {
            // Platform 1 m high ending at z = 0; run off it and press jump shortly after leaving.
            _w.Ground();
            _w.Box("Ledge", new Vector3(0f, 0.5f, -5f), new Vector3(4f, 1f, 10f));
            var m = _w.SpawnPlayer(new Vector3(0f, 1.05f, -2f));
            yield return null;
            _w.Settle();

            _w.Input.Move = Vector2.up;
            int guard = 0;
            while (m.IsGrounded && guard++ < 300) _w.Step(1);
            Assert.IsFalse(m.IsGrounded, "should have walked off the ledge");

            _w.Step(3); // 0.05 s after leaving, inside 0.12 s coyote window
            float yBefore = m.transform.position.y;
            _w.TapJump();
            _w.Step(10);
            Assert.That(m.transform.position.y, Is.GreaterThan(yBefore + 0.3f), "coyote jump should lift the character");
        }

        [UnityTest] // TC-M1-04
        public IEnumerator Dodge_CoversConfiguredDistance()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, -20f));
            yield return null;
            _w.Settle();

            Vector3 a = m.transform.position;
            _w.TapDodge();
            Assert.IsTrue(m.IsDodging);
            int guard = 0;
            while (m.IsDodging && guard++ < 120) _w.Step(1);
            float d = Horizontal(m.transform.position - a);

            float expected = _w.Config.dodgeDistance;
            Assert.That(d, Is.EqualTo(expected).Within(expected * 0.10f));
        }

        [UnityTest] // TC-M1-04
        public IEnumerator Dodge_RespectsCooldown()
        {
            _w.Ground();
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, -20f));
            yield return null;
            _w.Settle();

            _w.TapDodge();
            while (m.IsDodging) _w.Step(1);
            _w.TapDodge();
            Assert.IsFalse(m.IsDodging, "second dodge during cooldown must be ignored");

            _w.StepSeconds(_w.Config.dodgeCooldown + 0.05f);
            _w.TapDodge();
            Assert.IsTrue(m.IsDodging, "dodge should be available after cooldown");
        }

        [UnityTest] // TC-M1-05
        public IEnumerator Wall_NeverPassedThrough_100Attempts()
        {
            _w.Ground();
            const float wallZ = 5f, thickness = 0.2f;
            _w.Box("Wall", new Vector3(0f, 2f, wallZ), new Vector3(60f, 4f, thickness));
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;

            Random.InitState(1234);
            float limit = wallZ - thickness / 2f - _w.Config.radius + 0.02f;
            for (int attempt = 0; attempt < 100; attempt++)
            {
                float angle = Random.Range(-60f, 60f);
                m.Teleport(new Vector3(Random.Range(-4f, 4f), 0.05f, Random.Range(0f, 3f)), angle);
                _w.Settle();

                float rad = angle * Mathf.Deg2Rad;
                _w.Input.Move = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad));
                _w.Input.SprintHeld = true;
                if (attempt % 2 == 1) _w.TapDodge(); // half the attempts dash into the wall

                for (int i = 0; i < 90; i++)
                {
                    _w.Step(1);
                    if (attempt % 4 == 3 && i % 25 == 0) _w.TapDodge(); // repeated dashes when off cooldown
                    Assert.That(m.transform.position.z, Is.LessThan(limit),
                        $"attempt {attempt}: character entered the wall (z={m.transform.position.z:F3})");
                }
                _w.Input.SprintHeld = false;
            }
        }

        [UnityTest] // TC-M1-06
        public IEnumerator Slope30_IsClimbable_Slope50_IsNot()
        {
            _w.Ground();
            BuildRamp(new Vector3(-6f, 0f, 0f), 30f, 8f);
            BuildRamp(new Vector3(6f, 0f, 0f), 50f, 6f);

            var m = _w.SpawnPlayer(new Vector3(-6f, 0.05f, -2f));
            yield return null;
            _w.Settle();
            _w.Input.Move = Vector2.up;
            // Track the highest point: after ~4 s of walking the player runs off the far end of the landing.
            float maxClimbY = 0f;
            for (int i = 0; i < Mathf.CeilToInt(4f / TestWorld.Dt); i++)
            {
                _w.Step(1);
                maxClimbY = Mathf.Max(maxClimbY, m.transform.position.y);
            }
            Assert.That(maxClimbY, Is.GreaterThan(3f), "30° ramp should be climbable");

            m.Teleport(new Vector3(6f, 0.05f, -2f), 0f);
            _w.Settle();
            _w.Input.Move = Vector2.up;
            float maxY = 0f;
            for (int i = 0; i < 240; i++)
            {
                _w.Step(1);
                maxY = Mathf.Max(maxY, m.transform.position.y);
            }
            Assert.That(maxY, Is.LessThan(1.0f), "50° ramp should not be climbable");
        }

        [UnityTest] // TC-M1-07
        public IEnumerator Stairs_0_3m_AreClimbable()
        {
            _w.Ground();
            const float rise = 0.3f, run = 0.5f;
            for (int i = 0; i < 6; i++)
            {
                float h = rise * (i + 1);
                _w.Box($"Step{i}", new Vector3(0f, h / 2f, 1f + i * run + run / 2f), new Vector3(3f, h, run));
            }
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, -1f));
            yield return null;
            _w.Settle();
            _w.Input.Move = Vector2.up;
            // Track the highest point: the player keeps walking and steps off the far side of the top step.
            float maxY = 0f;
            for (int i = 0; i < Mathf.CeilToInt(3f / TestWorld.Dt); i++)
            {
                _w.Step(1);
                maxY = Mathf.Max(maxY, m.transform.position.y);
            }
            Assert.That(maxY, Is.GreaterThan(rise * 6f - 0.1f), "should reach the top step");
        }

        [UnityTest]
        public IEnumerator LowCeiling_StopsJumpWithoutClipping()
        {
            _w.Ground();
            _w.Box("Ceiling", new Vector3(0f, 2.2f + 0.2f, 0f), new Vector3(6f, 0.4f, 6f));
            var m = _w.SpawnPlayer(new Vector3(0f, 0.05f, 0f));
            yield return null;
            _w.Settle();

            float maxTop = 0f;
            _w.TapJump();
            for (int i = 0; i < 90; i++)
            {
                _w.Step(1);
                maxTop = Mathf.Max(maxTop, m.transform.position.y + _w.Config.height);
            }
            Assert.That(maxTop, Is.LessThanOrEqualTo(2.2f + 0.01f), "head must not enter the ceiling");
            Assert.IsTrue(m.IsGrounded);
        }

        private void BuildRamp(Vector3 start, float angle, float length)
        {
            const float thickness = 0.4f, width = 4f;
            float rad = angle * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(0f, Mathf.Sin(rad), Mathf.Cos(rad));
            Vector3 up = new Vector3(0f, Mathf.Cos(rad), -Mathf.Sin(rad));
            Vector3 center = start + dir * (length / 2f) - up * (thickness / 2f);
            _w.Box($"Ramp{angle}", center, new Vector3(width, thickness, length), Quaternion.Euler(-angle, 0f, 0f));
            float topY = Mathf.Sin(rad) * length;
            float topZ = start.z + Mathf.Cos(rad) * length;
            _w.Box($"Landing{angle}", new Vector3(start.x, topY / 2f, topZ + 1.5f), new Vector3(width, topY, 3f));
        }
    }
}
