using LacViet.AI;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public class BotBrainTests
    {
        private const float Dt = 1f / 30f;
        private BotConfig _cfg;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<BotConfig>();
            _cfg.ApplyPreset(BotDifficulty.Normal);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_cfg);

        private static BotPerception Alone(Vector3 pos, float speed = 0f) => new BotPerception
        {
            IsAlive = true, Position = pos, Speed = speed, HealthFraction = 1f, HasWeapon = true, OpeningRange = 2f, PickupReach = 2f,
        };

        private static BotPerception WithTarget(Vector3 pos, Vector3 target, float health = 1f)
        {
            BotPerception p = Alone(pos, 3f);
            p.HasTarget = true;
            p.TargetPosition = target;
            p.HealthFraction = health;
            return p;
        }

        /// <summary>Moves a point by the intent each tick (a stand-in for the motor) and returns the brain's intents.</summary>
        private static Vector3 Simulate(BotBrain brain, ref BotPerception p, float seconds, float speed, out int attacks, out float maxIdle)
        {
            attacks = 0;
            maxIdle = 0f;
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                BotIntent it = brain.Tick(Dt, p);
                if (it.Attack || it.Heavy) attacks++;
                Vector3 step = Vector3.ClampMagnitude(it.Move, 1f) * speed * Dt;
                p.Position += step;
                p.Speed = step.magnitude / Dt;
                maxIdle = Mathf.Max(maxIdle, brain.IdleTime);
            }
            return p.Position;
        }

        [Test]
        public void NoTarget_Wanders_AndNeverIdlesBeyondLimit()
        {
            var brain = new BotBrain(_cfg, 42, Vector3.zero);
            BotPerception p = Alone(Vector3.zero);
            Vector3 start = p.Position;
            Simulate(brain, ref p, 60f, 3.5f, out _, out float maxIdle);
            Assert.AreEqual(BotState.Wander, brain.State);
            Assert.Less(maxIdle, _cfg.maxIdleSeconds + Dt, "never idle longer than maxIdleSeconds");
            Assert.LessOrEqual(Vector3.Distance(p.Position, start), _cfg.wanderRadius + 2f, "stays around home");
        }

        [Test]
        public void IdleWatchdog_ForcesMovementWhenBodyDoesNotMove()
        {
            // Body never moves (e.g. blocked): the brain must keep asking to move and jump, never accept standing still.
            var brain = new BotBrain(_cfg, 7, Vector3.zero);
            BotPerception p = Alone(Vector3.zero);
            int jumps = 0, moving = 0;
            int n = Mathf.RoundToInt(10f / Dt);
            for (int i = 0; i < n; i++)
            {
                BotIntent it = brain.Tick(Dt, p);
                if (it.Jump) jumps++;
                if (it.Move.sqrMagnitude > 0.01f) moving++;
                Assert.Less(brain.IdleTime, _cfg.maxIdleSeconds + Dt);
            }
            Assert.Greater(jumps, 0, "stuck/idle handling jumps to get unstuck");
            Assert.Greater(moving, n / 2, "keeps trying to move");
        }

        [Test]
        public void FarTarget_Chases_WithSprint()
        {
            var brain = new BotBrain(_cfg, 1, Vector3.zero);
            BotIntent it = brain.Tick(Dt, WithTarget(Vector3.zero, new Vector3(0f, 0f, 15f)));
            Assert.AreEqual(BotState.Chase, brain.State);
            Assert.Greater(it.Move.z, 0.9f);
            Assert.IsTrue(it.Sprint);
            Assert.Greater(it.Aim.z, 0.9f);
        }

        [Test]
        public void TargetInRange_FightsAndAttacks()
        {
            var brain = new BotBrain(_cfg, 3, Vector3.zero);
            BotPerception p = WithTarget(Vector3.zero, new Vector3(0f, 0f, 1.8f));
            int attacks = 0, moving = 0;
            int n = Mathf.RoundToInt(5f / Dt);
            for (int i = 0; i < n; i++)
            {
                BotIntent it = brain.Tick(Dt, p);
                if (it.Attack || it.Heavy) attacks++;
                if (it.Move.sqrMagnitude > 0.01f) moving++;
            }
            Assert.AreEqual(BotState.Fight, brain.State);
            Assert.GreaterOrEqual(attacks, 3, "attacks several times in 5 s");
            Assert.Greater(moving, n / 2, "keeps footwork (strafing) between attacks instead of standing still");
        }

        [Test]
        public void LowHealth_Retreats_ThenComesBack()
        {
            var brain = new BotBrain(_cfg, 5, Vector3.zero);
            BotPerception p = WithTarget(Vector3.zero, new Vector3(0f, 0f, 2f), 0.1f);
            BotIntent it = brain.Tick(Dt, p);
            Assert.AreEqual(BotState.Retreat, brain.State);
            Assert.Less(it.Move.z, -0.9f, "moves away from the target");

            int n = Mathf.RoundToInt((_cfg.retreatDuration + 0.5f) / Dt);
            for (int i = 0; i < n; i++) brain.Tick(Dt, p);
            Assert.AreNotEqual(BotState.Retreat, brain.State, "retreat is time-limited (cooldown), no endless fleeing");
        }

        [Test]
        public void Unarmed_SeeksNearbyWeapon_AndPicksItUp()
        {
            var brain = new BotBrain(_cfg, 9, Vector3.zero);
            BotPerception p = Alone(Vector3.zero);
            p.HasWeapon = false;
            p.OpeningRange = 1.4f;
            p.HasPickup = true;
            p.PickupPosition = new Vector3(5f, 0f, 0f);

            BotIntent it = brain.Tick(Dt, p);
            Assert.AreEqual(BotState.SeekWeapon, brain.State);
            Assert.Greater(it.Move.x, 0.9f);

            p.Position = new Vector3(4.5f, 0f, 0f);
            it = brain.Tick(Dt, p);
            Assert.IsTrue(it.Interact);
        }

        [Test]
        public void Defence_ReactsOnlyAfterReactionTime()
        {
            _cfg.blockChance = 1f;
            _cfg.dodgeChance = 0f;
            _cfg.reactionTime = 0.3f;
            _cfg.reactionJitter = 0f;
            var brain = new BotBrain(_cfg, 11, Vector3.zero);
            BotPerception p = WithTarget(Vector3.zero, new Vector3(0f, 0f, 1.8f));
            brain.Tick(Dt, p);

            p.TargetWindingUp = true;
            p.TargetAttackCommitted = true; // windup is part of the committed swing
            float firstBlock = -1f;
            for (int i = 0; i < 30; i++)
            {
                BotIntent it = brain.Tick(Dt, p);
                if (it.Block) { firstBlock = (i + 1) * Dt; break; }
            }
            Assert.Greater(firstBlock, 0f, "blocks with blockChance = 1");
            Assert.AreEqual(0.3f, firstBlock, Dt + 1e-4f, "not before the reaction time (no superhuman bots)");
        }

        [Test]
        public void Defence_LateReactionToFinishedSwing_IsDropped()
        {
            // Regression (Unity PlayMode, TC-M2-18): a slow bot reacting after the swing ended used to raise its guard
            // exactly when the attacker's next combo hit landed, parrying every combo.
            _cfg.blockChance = 1f;
            _cfg.dodgeChance = 0f;
            _cfg.reactionTime = 0.5f;
            _cfg.reactionJitter = 0f;
            var brain = new BotBrain(_cfg, 12, Vector3.zero);
            BotPerception p = WithTarget(Vector3.zero, new Vector3(0f, 0f, 1.8f));
            brain.Tick(Dt, p);

            p.TargetWindingUp = true;
            p.TargetAttackCommitted = true;
            for (int i = 0; i < 6; i++) brain.Tick(Dt, p);  // 0.2 s windup
            p.TargetWindingUp = false;
            for (int i = 0; i < 3; i++) brain.Tick(Dt, p);  // 0.1 s active
            p.TargetAttackCommitted = false;                 // recovery: swing over
            for (int i = 0; i < 30; i++)
                Assert.IsFalse(brain.Tick(Dt, p).Block, "no block for a swing that already ended");
        }

        [Test]
        public void SameSeed_SameDecisions()
        {
            var a = new BotBrain(_cfg, 99, Vector3.zero);
            var b = new BotBrain(_cfg, 99, Vector3.zero);
            BotPerception pa = WithTarget(Vector3.zero, new Vector3(0f, 0f, 1.8f));
            BotPerception pb = pa;
            for (int i = 0; i < 300; i++)
            {
                BotIntent ia = a.Tick(Dt, pa);
                BotIntent ib = b.Tick(Dt, pb);
                Assert.AreEqual(ia.Attack, ib.Attack);
                Assert.AreEqual(ia.Block, ib.Block);
                Assert.AreEqual(ia.Move, ib.Move);
            }
        }

        [Test]
        public void Dead_DoesNothing()
        {
            var brain = new BotBrain(_cfg, 1, Vector3.zero);
            BotIntent it = brain.Tick(Dt, new BotPerception { IsAlive = false });
            Assert.AreEqual(BotState.Dead, brain.State);
            Assert.AreEqual(Vector3.zero, it.Move);
            Assert.IsFalse(it.Attack || it.Block || it.Jump);
        }

        [Test]
        public void Presets_AreValid_AndHarderIsFaster()
        {
            var easy = ScriptableObject.CreateInstance<BotConfig>();
            var hard = ScriptableObject.CreateInstance<BotConfig>();
            easy.ApplyPreset(BotDifficulty.Easy);
            hard.ApplyPreset(BotDifficulty.Hard);
            CollectionAssert.IsEmpty(easy.Validate());
            CollectionAssert.IsEmpty(_cfg.Validate());
            CollectionAssert.IsEmpty(hard.Validate());
            Assert.Less(hard.reactionTime, easy.reactionTime);
            Assert.Greater(hard.blockChance, easy.blockChance);
            Object.DestroyImmediate(easy);
            Object.DestroyImmediate(hard);
        }
    }
}
