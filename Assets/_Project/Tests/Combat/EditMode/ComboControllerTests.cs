using LacViet.Combat;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public class ComboControllerTests
    {
        private const float Dt = CombatTestData.Dt;
        private WeaponConfig _weapon;
        private ComboController _c;

        [SetUp]
        public void SetUp()
        {
            _weapon = CombatTestData.Weapon();
            _c = new ComboController(_weapon, 0.2f, 0.3f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_weapon);

        private ComboTickResult Press(bool heavy = false, float stamina = 100f) =>
            _c.Tick(Dt, !heavy, heavy, true, stamina);

        private void Wait(float seconds, float stamina = 100f)
        {
            int n = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < n; i++) _c.Tick(Dt, false, false, true, stamina);
        }

        private float RunUntilPhase(AttackPhase phase, float limit = 5f)
        {
            float t = 0f;
            while (_c.Phase != phase && t < limit)
            {
                _c.Tick(Dt, false, false, true, 100f);
                t += Dt;
            }
            return t;
        }

        [Test]
        public void LightPress_StartsFirstStepImmediately()
        {
            ComboTickResult r = Press();
            Assert.IsTrue(r.Started);
            Assert.IsFalse(r.Heavy);
            Assert.AreEqual(0, r.ComboIndex);
            Assert.AreEqual(AttackPhase.Windup, _c.Phase);
            Assert.AreSame(_weapon.combo[0], _c.Current);
        }

        [Test]
        public void Phases_FollowConfiguredDurations()
        {
            Press();
            float windup = RunUntilPhase(AttackPhase.Active);
            float active = RunUntilPhase(AttackPhase.Recovery);
            float recovery = RunUntilPhase(AttackPhase.None);
            Assert.AreEqual(0.2f, windup, Dt + 1e-4f);
            Assert.AreEqual(0.1f, active, Dt + 1e-4f);
            Assert.AreEqual(0.3f, recovery, Dt + 1e-4f);
            Assert.AreEqual(0.6f, windup + active + recovery, Dt + 1e-4f);
        }

        [Test]
        public void PressInRecovery_ChainsThroughComboAndWraps()
        {
            Press();
            for (int expected = 1; expected <= 3; expected++)
            {
                RunUntilPhase(AttackPhase.Recovery);
                ComboTickResult r = Press();
                Assert.IsTrue(r.Started, $"step {expected} should start");
                Assert.AreEqual(expected % 3, r.ComboIndex);
            }
        }

        [Test]
        public void PressShortlyAfterSwing_ContinuesCombo()
        {
            Press();
            RunUntilPhase(AttackPhase.None);
            Wait(0.15f); // inside the 0.3 s continue window
            ComboTickResult r = Press();
            Assert.IsTrue(r.Started);
            Assert.AreEqual(1, r.ComboIndex);
        }

        [Test]
        public void PressTooLate_RestartsCombo()
        {
            Press();
            RunUntilPhase(AttackPhase.None);
            Wait(0.5f); // past the continue window
            ComboTickResult r = Press();
            Assert.IsTrue(r.Started);
            Assert.AreEqual(0, r.ComboIndex);
        }

        [Test]
        public void PressDuringActive_IsBufferedIntoNextStep()
        {
            Press();
            RunUntilPhase(AttackPhase.Active);
            Press(); // recovery starts ~0.1 s later, inside the 0.2 s buffer
            float t = 0f;
            while (_c.ComboIndex != 1 && t < 1f)
            {
                _c.Tick(Dt, false, false, true, 100f);
                t += Dt;
            }
            Assert.AreEqual(1, _c.ComboIndex, "buffered press started step 2");
            Assert.AreEqual(AttackPhase.Windup, _c.Phase);
            Assert.LessOrEqual(t, 0.1f + Dt + 1e-4f, "as soon as recovery began (end of the 0.1 s active phase)");
        }

        [Test]
        public void PressTooEarly_IsDropped()
        {
            Press();
            Press(); // during windup: recovery begins ~0.3 s later, buffer is only 0.2 s
            RunUntilPhase(AttackPhase.Recovery);
            Assert.AreEqual(0, _c.ComboIndex);
            Assert.AreEqual(AttackPhase.Recovery, _c.Phase);
        }

        [Test]
        public void Heavy_StartsFromIdle_AndLightAfterHeavyRestartsCombo()
        {
            ComboTickResult r = Press(heavy: true);
            Assert.IsTrue(r.Started);
            Assert.IsTrue(r.Heavy);
            Assert.AreSame(_weapon.heavy, _c.Current);
            Assert.IsTrue(_c.CurrentIsHeavy);
            RunUntilPhase(AttackPhase.None);
            r = Press();
            Assert.AreEqual(0, r.ComboIndex);
        }

        [Test]
        public void Heavy_CanCancelLightRecovery()
        {
            Press();
            RunUntilPhase(AttackPhase.Recovery);
            ComboTickResult r = Press(heavy: true);
            Assert.IsTrue(r.Started);
            Assert.IsTrue(r.Heavy);
        }

        [Test]
        public void NotEnoughStamina_DoesNotStart()
        {
            ComboTickResult r = Press(stamina: 5f);
            Assert.IsFalse(r.Started);
            Assert.AreEqual(AttackPhase.None, _c.Phase);
            _c.Cancel(); // drop the buffered light press
            r = Press(heavy: true, stamina: 20f);
            Assert.IsFalse(r.Started, "heavy costs 25");
        }

        [Test]
        public void DisallowedStart_StaysBufferedBriefly()
        {
            _c.Tick(Dt, true, false, false, 100f); // e.g. still stunned
            Assert.AreEqual(AttackPhase.None, _c.Phase);
            ComboTickResult r = _c.Tick(Dt, false, false, true, 100f);
            Assert.IsTrue(r.Started, "buffered press fires once allowed");

            _c.Cancel();
            _c.Tick(Dt, true, false, false, 100f);
            for (int i = 0; i < 20; i++) _c.Tick(Dt, false, false, false, 100f); // 0.33 s > buffer
            r = _c.Tick(Dt, false, false, true, 100f);
            Assert.IsFalse(r.Started, "buffer expired");
        }

        [Test]
        public void Cancel_ResetsEverything()
        {
            Press();
            int swing = _c.SwingId;
            _c.Cancel();
            Assert.AreEqual(AttackPhase.None, _c.Phase);
            Assert.AreEqual(-1, _c.ComboIndex);
            Assert.IsNull(_c.Current);
            ComboTickResult r = Press();
            Assert.AreEqual(0, r.ComboIndex);
            Assert.AreEqual(swing + 1, _c.SwingId);
        }

        [Test]
        public void CommittedOnlyDuringWindupAndActive()
        {
            Press();
            Assert.IsTrue(_c.IsCommitted);
            RunUntilPhase(AttackPhase.Active);
            Assert.IsTrue(_c.IsCommitted);
            RunUntilPhase(AttackPhase.Recovery);
            Assert.IsFalse(_c.IsCommitted);
            Assert.IsTrue(_c.IsBusy);
        }
    }
}
