using LacViet.Player;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public class MovementLogicTests
    {
        private const float Dt = 1f / 60f;

        [Test]
        public void JumpVelocity_ReachesConfiguredHeight()
        {
            float v = MovementMath.JumpVelocity(1.4f, 25f);
            float apex = v * v / (2f * 25f);
            Assert.That(apex, Is.EqualTo(1.4f).Within(1e-4f));
        }

        [Test]
        public void JumpVelocity_InvalidInputs_ReturnZero()
        {
            Assert.AreEqual(0f, MovementMath.JumpVelocity(0f, 25f));
            Assert.AreEqual(0f, MovementMath.JumpVelocity(1f, 0f));
        }

        [Test]
        public void ViewRelativeDirection_ForwardFollowsViewYaw()
        {
            Vector3 d0 = MovementMath.ViewRelativeDirection(Vector2.up, 0f);
            Vector3 d90 = MovementMath.ViewRelativeDirection(Vector2.up, 90f);
            Assert.That(Vector3.Distance(d0, Vector3.forward), Is.LessThan(1e-4f));
            Assert.That(Vector3.Distance(d90, Vector3.right), Is.LessThan(1e-4f));
        }

        [Test]
        public void ViewRelativeDirection_ClampsDiagonalMagnitude()
        {
            Vector3 d = MovementMath.ViewRelativeDirection(new Vector2(1f, 1f), 33f);
            Assert.That(d.magnitude, Is.LessThanOrEqualTo(1.0001f));
            Assert.AreEqual(0f, d.y);
        }

        [Test]
        public void StepHorizontalVelocity_NeverOvershootsTarget()
        {
            Vector3 v = Vector3.zero;
            Vector3 target = new Vector3(0f, 0f, 6.5f);
            for (int i = 0; i < 120; i++)
            {
                v = MovementMath.StepHorizontalVelocity(v, target, 40f, Dt);
                Assert.That(v.magnitude, Is.LessThanOrEqualTo(target.magnitude + 1e-4f));
            }
            Assert.That(Vector3.Distance(v, target), Is.LessThan(1e-4f));
        }

        [Test]
        public void ApplyGravity_IsLimitedByTerminalSpeed()
        {
            float v = 0f;
            for (int i = 0; i < 600; i++) v = MovementMath.ApplyGravity(v, 25f, 40f, Dt);
            Assert.AreEqual(-40f, v, 1e-4f);
        }

        // ---- JumpTimer ----

        [Test]
        public void JumpTimer_GroundedPress_JumpsImmediately()
        {
            var t = new JumpTimer(0.12f, 0.15f);
            Assert.IsTrue(t.Tick(Dt, grounded: true, jumpPressed: true));
        }

        [Test]
        public void JumpTimer_BufferedPressBeforeLanding_JumpsOnLanding()
        {
            var t = new JumpTimer(0.12f, 0.15f);
            // Airborne for a while (coyote expired).
            for (int i = 0; i < 30; i++) Assert.IsFalse(t.Tick(Dt, false, false));
            Assert.IsFalse(t.Tick(Dt, false, true)); // press in the air
            for (int i = 0; i < 5; i++) Assert.IsFalse(t.Tick(Dt, false, false)); // ~0.1 s later...
            Assert.IsTrue(t.Tick(Dt, true, false), "buffered jump should fire on landing");
        }

        [Test]
        public void JumpTimer_PressTooEarly_IsForgotten()
        {
            var t = new JumpTimer(0.12f, 0.15f);
            for (int i = 0; i < 30; i++) t.Tick(Dt, false, false);
            t.Tick(Dt, false, true);
            for (int i = 0; i < 12; i++) t.Tick(Dt, false, false); // 0.2 s > buffer
            Assert.IsFalse(t.Tick(Dt, true, false));
        }

        [Test]
        public void JumpTimer_CoyoteTime_AllowsLateJump()
        {
            var t = new JumpTimer(0.12f, 0.15f);
            t.Tick(Dt, true, false);
            for (int i = 0; i < 5; i++) Assert.IsFalse(t.Tick(Dt, false, false)); // ~0.083 s off the ledge
            Assert.IsTrue(t.Tick(Dt, false, true));
        }

        [Test]
        public void JumpTimer_AfterCoyoteExpires_NoJump()
        {
            var t = new JumpTimer(0.12f, 0.15f);
            t.Tick(Dt, true, false);
            for (int i = 0; i < 10; i++) t.Tick(Dt, false, false); // 0.167 s
            Assert.IsFalse(t.Tick(Dt, false, true));
        }

        [Test]
        public void JumpTimer_NoDoubleJumpInAir()
        {
            var t = new JumpTimer(0.12f, 0.15f);
            Assert.IsTrue(t.Tick(Dt, true, true));
            for (int i = 0; i < 3; i++)
            {
                Assert.IsFalse(t.Tick(Dt, false, true), "second press mid-air must not jump");
            }
        }

        // ---- DodgeState ----

        [Test]
        public void Dodge_CoversConfiguredDistanceExactly()
        {
            var d = new DodgeState(4f, 0.35f, 0.8f, 0.05f, 0.25f);
            Assert.IsTrue(d.TryStart(Vector3.forward));
            Vector3 total = Vector3.zero;
            for (int i = 0; i < 60; i++) total += d.Tick(Dt);
            Assert.That(total.magnitude, Is.EqualTo(4f).Within(1e-3f));
            Assert.IsFalse(d.IsActive);
        }

        [Test]
        public void Dodge_CooldownBlocksThenAllows()
        {
            var d = new DodgeState(4f, 0.35f, 0.8f, 0.05f, 0.25f);
            Assert.IsTrue(d.TryStart(Vector3.forward));
            float t = 0f;
            // Still blocked just before duration + cooldown.
            while (t < 0.35f + 0.8f - 0.05f) { d.Tick(Dt); t += Dt; }
            Assert.IsFalse(d.TryStart(Vector3.forward), "should still be on cooldown");
            while (t < 0.35f + 0.8f + 0.05f) { d.Tick(Dt); t += Dt; }
            Assert.IsTrue(d.TryStart(Vector3.forward), "cooldown should have elapsed");
        }

        [Test]
        public void Dodge_InvulnerabilityWindowMatchesConfig()
        {
            var d = new DodgeState(4f, 0.35f, 0.8f, 0.05f, 0.25f);
            d.TryStart(Vector3.forward);
            float invulnTime = 0f;
            float firstInvuln = -1f, lastInvuln = -1f, t = 0f;
            for (int i = 0; i < 60; i++)
            {
                if (d.IsInvulnerable)
                {
                    invulnTime += Dt;
                    if (firstInvuln < 0f) firstInvuln = t;
                    lastInvuln = t;
                }
                d.Tick(Dt);
                t += Dt;
            }
            Assert.That(firstInvuln, Is.EqualTo(0.05f).Within(Dt + 1e-4f));
            Assert.That(lastInvuln, Is.EqualTo(0.25f).Within(Dt + 1e-4f));
            Assert.That(invulnTime, Is.EqualTo(0.20f).Within(Dt + 1e-4f));
        }

        [Test]
        public void Dodge_ZeroDirection_IsRejected()
        {
            var d = new DodgeState(4f, 0.35f, 0.8f, 0.05f, 0.25f);
            Assert.IsFalse(d.TryStart(Vector3.zero));
            Assert.IsFalse(d.TryStart(Vector3.up));
        }
    }
}
