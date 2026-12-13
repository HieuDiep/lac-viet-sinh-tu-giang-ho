using LacViet.Beasts;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    /// <summary>TC-BEAST-01..08: temperament, leash, flee, attack cadence, never idle.</summary>
    public sealed class BeastBrainTests
    {
        private static BeastPerception P(Vector3 pos, Vector3? target = null, float speed = 1f, float health = 1f, bool hit = false)
        {
            return new BeastPerception
            {
                IsAlive = true, Position = pos, Home = Vector3.zero, Speed = speed, HealthFraction = health, WasHit = hit,
                HasTarget = target.HasValue, TargetPosition = target ?? pos, AttackReach = 2f,
            };
        }

        [Test]
        public void Aggressive_ChasesTargetInAggroRange()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Aggressive), 1);
            BeastIntent it = brain.Tick(SurvivalTestData.Dt, P(Vector3.zero, new Vector3(6f, 0f, 0f)));
            Assert.AreEqual(BeastState.Chase, brain.State);
            Assert.Greater(it.Move.x, 0.9f);
            Assert.IsTrue(it.Sprint);
        }

        [Test]
        public void Aggressive_AttacksInReach_WithCooldown()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Aggressive), 1);
            int attacks = 0;
            for (int i = 0; i < 60; i++) // 2 s, interval 0.5 s
            {
                BeastIntent it = brain.Tick(SurvivalTestData.Dt, P(Vector3.zero, new Vector3(1.5f, 0f, 0f)));
                Assert.AreEqual(BeastState.Attack, brain.State);
                if (it.Attack || it.Heavy) attacks++;
            }
            Assert.That(attacks, Is.InRange(3, 5));
        }

        [Test]
        public void Territorial_IgnoresPasserBy_UntilHit()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Territorial), 1);
            Vector3 target = new Vector3(7f, 0f, 0f); // outside 60% of the 8 m territory
            brain.Tick(SurvivalTestData.Dt, P(Vector3.zero, target));
            Assert.AreEqual(BeastState.Roam, brain.State);
            brain.Tick(SurvivalTestData.Dt, P(Vector3.zero, target, hit: true));
            Assert.AreEqual(BeastState.Chase, brain.State);
        }

        [Test]
        public void Territorial_DefendsTheDen()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Territorial), 1);
            brain.Tick(SurvivalTestData.Dt, P(new Vector3(4f, 0f, 0f), new Vector3(1f, 0f, 0f)));
            Assert.AreNotEqual(BeastState.Roam, brain.State);
        }

        [Test]
        public void Timid_RunsAway()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Timid), 1);
            BeastIntent it = brain.Tick(SurvivalTestData.Dt, P(Vector3.zero, new Vector3(5f, 0f, 0f)));
            Assert.AreEqual(BeastState.Flee, brain.State);
            Assert.Less(it.Move.x, 0f);
            Assert.IsFalse(it.Attack);
        }

        [Test]
        public void Leash_ReturnsHome_AndForgetsTheFight()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Aggressive), 1);
            Vector3 far = new Vector3(30f, 0f, 0f); // beyond 25 m leash
            BeastIntent it = brain.Tick(SurvivalTestData.Dt, P(far, far + new Vector3(2f, 0f, 0f)));
            Assert.AreEqual(BeastState.Return, brain.State);
            Assert.Less(it.Move.x, -0.9f);
            // Keeps returning until well inside the territory, even with a target next to it.
            brain.Tick(SurvivalTestData.Dt, P(new Vector3(10f, 0f, 0f), new Vector3(11f, 0f, 0f)));
            Assert.AreEqual(BeastState.Return, brain.State);
            brain.Tick(SurvivalTestData.Dt, P(new Vector3(3f, 0f, 0f), new Vector3(4f, 0f, 0f)));
            Assert.AreNotEqual(BeastState.Return, brain.State);
        }

        [Test]
        public void NormalBeast_FleesWhenBadlyHurt_BossNever()
        {
            var normal = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Aggressive), 1);
            normal.Tick(SurvivalTestData.Dt, P(Vector3.zero, new Vector3(1.5f, 0f, 0f), health: 0.1f));
            Assert.AreEqual(BeastState.Flee, normal.State);

            var boss = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Aggressive, boss: true), 1);
            boss.Tick(SurvivalTestData.Dt, P(Vector3.zero, new Vector3(1.5f, 0f, 0f), health: 0.05f));
            Assert.AreEqual(BeastState.Attack, boss.State);
        }

        [Test]
        public void Roaming_NeverStandsStillLongerThanMaxIdle()
        {
            var cfg = SurvivalTestData.Beast(BeastTemperament.Territorial);
            var brain = new BeastBrain(cfg, 5);
            Vector3 pos = Vector3.zero;
            float still = 0f, longest = 0f;
            for (int i = 0; i < 30 * 60; i++) // one minute
            {
                BeastIntent it = brain.Tick(SurvivalTestData.Dt, P(pos, null, speed: 0f));
                Vector3 step = it.Move * 2f * SurvivalTestData.Dt; // simulated 2 m/s walk
                pos += step;
                still = step.sqrMagnitude > 1e-8f ? 0f : still + SurvivalTestData.Dt;
                if (still > longest) longest = still;
                Assert.LessOrEqual((pos - Vector3.zero).magnitude, cfg.leashRange, "roams inside its territory");
            }
            Assert.Less(longest, cfg.maxIdleSeconds + 0.05f);
        }

        [Test]
        public void Dead_DoesNothing_ThenResetsOnRevive()
        {
            var brain = new BeastBrain(SurvivalTestData.Beast(BeastTemperament.Aggressive), 1);
            BeastIntent it = brain.Tick(SurvivalTestData.Dt, new BeastPerception { IsAlive = false });
            Assert.AreEqual(BeastState.Dead, brain.State);
            Assert.AreEqual(Vector3.zero, it.Move);
            brain.Tick(SurvivalTestData.Dt, P(Vector3.zero));
            Assert.AreEqual(BeastState.Roam, brain.State);
        }
    }
}
