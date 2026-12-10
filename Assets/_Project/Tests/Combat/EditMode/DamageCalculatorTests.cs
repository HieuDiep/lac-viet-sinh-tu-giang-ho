using LacViet.Combat;
using LacViet.Core;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public class DamageCalculatorTests
    {
        private CombatConfig _cfg;

        [SetUp]
        public void SetUp() => _cfg = CombatTestData.Combat();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_cfg);

        private static DamageInfo Hit(float amount, bool heavy = false) =>
            new DamageInfo(amount, 0.3f, heavy, Vector3.forward, Vector3.zero, 1);

        private static DefenseState Guard(bool parryWindow, float stamina = 100f) => new DefenseState
        {
            Blocking = true, ParryWindow = parryWindow, FacingAttacker = true, Stamina = stamina,
        };

        [Test]
        public void CleanHit_FullDamageAndHitStun()
        {
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f), new DefenseState { Stamina = 100f }, _cfg);
            Assert.AreEqual(DamageResult.Hit, o.Result);
            Assert.AreEqual(20f, o.Damage, 1e-4f);
            Assert.AreEqual(0.3f, o.DefenderStun, 1e-4f);
        }

        [Test]
        public void Block_ReducesDamageAndCostsStamina()
        {
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f), Guard(false), _cfg);
            Assert.AreEqual(DamageResult.Blocked, o.Result);
            Assert.AreEqual(4f, o.Damage, 1e-4f, "80% reduction");
            Assert.AreEqual(20f, o.StaminaCost, 1e-4f);
            Assert.AreEqual(_cfg.blockStunSeconds, o.DefenderStun, 1e-4f);
        }

        [Test]
        public void Block_HeavyAttackIsReducedLess()
        {
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f, true), Guard(false), _cfg);
            Assert.AreEqual(DamageResult.Blocked, o.Result);
            Assert.AreEqual(12f, o.Damage, 1e-4f, "40% reduction for heavy");
        }

        [Test]
        public void Block_WithoutStamina_BreaksGuard()
        {
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f), Guard(false, 5f), _cfg);
            Assert.AreEqual(DamageResult.GuardBroken, o.Result);
            Assert.AreEqual(20f, o.Damage, 1e-4f);
            Assert.AreEqual(5f, o.StaminaCost, 1e-4f, "drains what is left");
            Assert.AreEqual(_cfg.guardBreakStunSeconds, o.DefenderStun, 1e-4f);
        }

        [Test]
        public void Block_FromBehind_IsACleanHit()
        {
            DefenseState d = Guard(true);
            d.FacingAttacker = false;
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f), d, _cfg);
            Assert.AreEqual(DamageResult.Hit, o.Result);
            Assert.AreEqual(20f, o.Damage, 1e-4f);
        }

        [Test]
        public void Parry_NoDamageAndStunsAttacker()
        {
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f), Guard(true), _cfg);
            Assert.AreEqual(DamageResult.Parried, o.Result);
            Assert.AreEqual(0f, o.Damage);
            Assert.AreEqual(0f, o.StaminaCost);
            Assert.AreEqual(_cfg.parryStunSeconds, o.AttackerStun, 1e-4f);
        }

        [Test]
        public void Parry_HeavyWhenDisabled_FallsBackToBlock()
        {
            _cfg.heavyCanBeParried = false;
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f, true), Guard(true), _cfg);
            Assert.AreEqual(DamageResult.Blocked, o.Result);
        }

        [Test]
        public void DodgeInvulnerability_AvoidsHit()
        {
            DamageOutcome o = DamageCalculator.Resolve(Hit(20f), new DefenseState { Invulnerable = true }, _cfg);
            Assert.AreEqual(DamageResult.Dodged, o.Result);
            Assert.AreEqual(0f, o.Damage);
        }

        [Test]
        public void Unblockable_IgnoresGuardAndInvulnerability()
        {
            DefenseState d = Guard(true);
            d.Invulnerable = true;
            DamageOutcome o = DamageCalculator.Resolve(DamageInfo.Environment(5f), d, _cfg);
            Assert.AreEqual(DamageResult.Hit, o.Result);
            Assert.AreEqual(5f, o.Damage, 1e-4f);
        }

        [Test]
        public void ZeroDamage_IsIgnored()
        {
            Assert.AreEqual(DamageResult.Ignored, DamageCalculator.Resolve(Hit(0f), new DefenseState(), _cfg).Result);
        }
    }
}
