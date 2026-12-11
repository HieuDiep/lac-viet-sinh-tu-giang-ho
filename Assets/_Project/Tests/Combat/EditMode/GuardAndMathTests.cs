using LacViet.Combat;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public class GuardAndMathTests
    {
        private const float Dt = CombatTestData.Dt;

        [Test]
        public void Guard_ParryWindowOnlyRightAfterRaising()
        {
            var g = new GuardState(0.2f, 0.6f);
            g.Tick(Dt, true, true);
            Assert.IsTrue(g.IsBlocking);
            Assert.IsTrue(g.IsParryWindow);
            for (int i = 0; i < 15; i++) g.Tick(Dt, true, true); // 0.25 s
            Assert.IsTrue(g.IsBlocking);
            Assert.IsFalse(g.IsParryWindow);
        }

        [Test]
        public void Guard_MashingDoesNotGiveNewParryWindowDuringCooldown()
        {
            var g = new GuardState(0.2f, 0.6f);
            g.Tick(Dt, true, true);
            g.Tick(Dt, false, true);
            g.Tick(Dt, true, true); // re-raised 2 frames later
            Assert.IsTrue(g.IsBlocking);
            Assert.IsFalse(g.IsParryWindow);

            g.Tick(Dt, false, true);
            for (int i = 0; i < 40; i++) g.Tick(Dt, false, true); // > 0.6 s
            g.Tick(Dt, true, true);
            Assert.IsTrue(g.IsParryWindow, "window available again after cooldown");
        }

        [Test]
        public void Guard_CannotBlockWhenNotAllowed()
        {
            var g = new GuardState(0.2f, 0.6f);
            g.Tick(Dt, true, false);
            Assert.IsFalse(g.IsBlocking);
        }

        [Test]
        public void Cone_HitsInFrontWithinRange()
        {
            Vector3 o = Vector3.zero;
            Assert.IsTrue(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(0f, 0f, 1.8f), 2f, 90f, 0.35f, 1f));
            Assert.IsTrue(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(0f, 0f, 2.3f), 2f, 90f, 0.35f, 1f), "radius extends reach");
            Assert.IsFalse(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(0f, 0f, 2.5f), 2f, 90f, 0.35f, 1f));
        }

        [Test]
        public void Cone_RejectsBehindAndOutsideArc()
        {
            Vector3 o = Vector3.zero;
            Assert.IsFalse(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(0f, 0f, -1.5f), 2f, 90f, 0.35f, 1f));
            Assert.IsFalse(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(1.5f, 0f, 0.1f), 2f, 90f, 0.35f, 1f));
            Assert.IsTrue(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(1.5f, 0f, 0.1f), 2f, 200f, 0.35f, 1f));
            Assert.IsTrue(MeleeHitMath.InAttackCone(o, Vector3.forward, new Vector3(0f, 0f, -1.5f), 2f, 360f, 0.35f, 1f));
        }

        [Test]
        public void Cone_RejectsLargeHeightDifference()
        {
            Assert.IsFalse(MeleeHitMath.InAttackCone(Vector3.zero, Vector3.forward, new Vector3(0f, 2f, 1f), 2f, 90f, 0.35f, 1f));
        }

        [Test]
        public void Facing_UsesBlockArc()
        {
            Assert.IsTrue(MeleeHitMath.IsFacing(Vector3.forward, new Vector3(0.5f, 0f, 1f), 140f));
            Assert.IsFalse(MeleeHitMath.IsFacing(Vector3.forward, new Vector3(0f, 0f, -1f), 140f));
            Assert.IsFalse(MeleeHitMath.IsFacing(Vector3.forward, new Vector3(1f, 0f, -0.1f), 140f));
        }

        [Test]
        public void AttackButton_TapIsLightOnRelease_HoldIsHeavyOnce()
        {
            var b = new AttackButtonInterpreter();
            b.Tick(true, Dt, 0.35f);
            Assert.IsFalse(b.LightPressed || b.HeavyPressed);
            b.Tick(false, Dt, 0.35f);
            Assert.IsTrue(b.LightPressed);
            Assert.IsFalse(b.HeavyPressed);

            int heavy = 0, light = 0;
            for (int i = 0; i < 60; i++)
            {
                b.Tick(true, Dt, 0.35f);
                if (b.HeavyPressed) heavy++;
                if (b.LightPressed) light++;
            }
            b.Tick(false, Dt, 0.35f);
            if (b.LightPressed) light++;
            Assert.AreEqual(1, heavy);
            Assert.AreEqual(0, light, "releasing after a heavy does not add a light attack");
        }
    }
}
