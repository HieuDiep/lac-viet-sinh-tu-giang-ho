using System.Collections;
using LacViet.Combat;
using LacViet.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    public class CombatPlayModeTests
    {
        private M2TestWorld _w;

        [SetUp]
        public void SetUp() => _w = new M2TestWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        /// <summary>A at origin facing +Z, B in front facing A.</summary>
        private void Duel(float distance, out TestCharacter a, out TestCharacter b)
        {
            _w.Ground();
            a = _w.SpawnFighter("A", Vector3.zero, 0f, _w.Sword);
            b = _w.SpawnFighter("B", new Vector3(0f, 0f, distance), 180f, _w.Sword);
        }

        [UnityTest] // TC-M2-01
        public IEnumerator LightAttack_HitsTargetInFront_ExactlyOnce()
        {
            Duel(1.8f, out var a, out var b);
            yield return null;
            int hits = 0;
            a.Fighter.HitLanded += (t, r) => hits++;

            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);

            Assert.AreEqual(1, hits, "one swing hits a target once");
            Assert.AreEqual(_w.Combat.maxHealth - 20f, b.Fighter.Health.Current, 1e-3f);
            Assert.IsTrue(a.Fighter.Stamina.Current < _w.Combat.maxStamina, "attacking costs stamina");
        }

        [UnityTest] // TC-M2-02
        public IEnumerator Attack_DoesNotHitThroughWall()
        {
            Duel(1.8f, out var a, out var b);
            _w.Box("ThinWall", new Vector3(0f, 1.5f, 0.9f), new Vector3(4f, 3f, 0.2f));
            yield return null;

            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);
            Assert.AreEqual(_w.Combat.maxHealth, b.Fighter.Health.Current, "no damage through a wall");
        }

        [UnityTest] // TC-M2-02
        public IEnumerator Attack_MissesTargetBehindOrOutOfRange()
        {
            _w.Ground();
            var a = _w.SpawnFighter("A", Vector3.zero, 0f, _w.Sword);
            var behind = _w.SpawnFighter("Behind", new Vector3(0f, 0f, -1.5f), 0f);
            var far = _w.SpawnFighter("Far", new Vector3(0f, 0f, 4f), 180f);
            yield return null;

            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);
            Assert.AreEqual(_w.Combat.maxHealth, behind.Fighter.Health.Current);
            Assert.AreEqual(_w.Combat.maxHealth, far.Fighter.Health.Current);
        }

        [UnityTest] // TC-M2-03
        public IEnumerator Combo_TwoPressesInRhythm_HitTwice()
        {
            Duel(1.8f, out var a, out var b);
            yield return null;
            a.Actions.AttackPressed = true;
            _w.StepSeconds(0.35f); // inside recovery of step 1
            a.Actions.AttackPressed = true;
            _w.Step(1);
            Assert.AreEqual(1, a.Fighter.ComboIndex);
            _w.StepSeconds(1f);
            // b has no block input, so both swings land.
            Assert.AreEqual(_w.Combat.maxHealth - 40f, b.Fighter.Health.Current, 1e-3f);
        }

        [UnityTest] // TC-M2-04
        public IEnumerator Block_ReducesDamage()
        {
            Duel(1.8f, out var a, out var b);
            yield return null;
            b.Actions.BlockHeld = true;
            _w.StepSeconds(0.5f); // parry window long gone
            a.Actions.AttackPressed = true;
            DamageResult result = DamageResult.Ignored;
            a.Fighter.HitLanded += (t, r) => result = r;
            _w.StepSeconds(1f);

            Assert.AreEqual(DamageResult.Blocked, result);
            float expected = 20f * (1f - _w.Combat.blockDamageReduction);
            Assert.AreEqual(_w.Combat.maxHealth - expected, b.Fighter.Health.Current, 1e-3f);
            Assert.IsTrue(b.Fighter.IsBlocking, "guard stays up after blocking");
        }

        [UnityTest] // TC-M2-05
        public IEnumerator Parry_InWindow_NoDamage_AttackerStunned()
        {
            Duel(1.8f, out var a, out var b);
            yield return null;
            a.Actions.AttackPressed = true;
            _w.StepSeconds(0.15f); // windup is 0.2 s
            b.Actions.BlockHeld = true; // raised ~0.05 s before the hit frames
            DamageResult result = DamageResult.Ignored;
            a.Fighter.HitLanded += (t, r) => result = r;
            _w.StepSeconds(0.2f);

            Assert.AreEqual(DamageResult.Parried, result);
            Assert.AreEqual(_w.Combat.maxHealth, b.Fighter.Health.Current);
            Assert.IsTrue(a.Fighter.IsStunned, "attacker is stunned after being parried");
            Assert.IsFalse(a.Fighter.IsAttacking);
        }

        [UnityTest] // TC-M2-06
        public IEnumerator DodgeInvulnerability_AvoidsDamage()
        {
            Duel(1.8f, out var a, out var b);
            b.Fighter.SetMotorState(new FakeMotorState { IsDodging = true, IsInvulnerable = true });
            yield return null;
            DamageResult result = DamageResult.Ignored;
            a.Fighter.HitLanded += (t, r) => result = r;
            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);
            Assert.AreEqual(DamageResult.Dodged, result);
            Assert.AreEqual(_w.Combat.maxHealth, b.Fighter.Health.Current);
        }

        [UnityTest] // TC-M2-07
        public IEnumerator Teammates_DoNotHitEachOther()
        {
            Duel(1.8f, out var a, out var b);
            a.Fighter.TeamId = 1;
            b.Fighter.TeamId = 1;
            yield return null;
            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);
            Assert.AreEqual(_w.Combat.maxHealth, b.Fighter.Health.Current);
        }

        [UnityTest] // TC-M2-08
        public IEnumerator LethalHit_Kills_AndDeadIgnoreDamage()
        {
            Duel(1.8f, out var a, out var b);
            yield return null;
            b.Fighter.Health.ApplyDamage(_w.Combat.maxHealth - 5f);
            bool died = false;
            b.Fighter.Died += () => died = true;
            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);
            Assert.IsTrue(died);
            Assert.IsFalse(b.Fighter.IsAlive);
            Assert.AreEqual(DamageResult.Ignored, b.Fighter.ApplyDamage(new DamageInfo(10f, 0f, false, Vector3.forward, Vector3.zero, 1)));
        }

        [UnityTest] // TC-M2-09
        public IEnumerator SoftLock_TurnsTowardEnemyOffToTheSide()
        {
            _w.Ground();
            var a = _w.SpawnFighter("A", Vector3.zero, 0f, _w.Sword);
            // ~63° off A's facing: outside the swing arc (±50° + body radius) but inside the soft-lock arc.
            var b = _w.SpawnFighter("B", new Vector3(1.8f, 0f, 0.9f), 0f);
            _w.Combat.softLockArcDegrees = 160f;
            yield return null;
            a.Actions.AttackPressed = true;
            _w.StepSeconds(1f);
            Assert.Less(b.Fighter.Health.Current, _w.Combat.maxHealth, "soft lock aimed the swing at B");
        }

        [UnityTest] // TC-M2-19 (regression, review finding 3)
        public IEnumerator LongFrame_SkippingActivePhase_StillHits()
        {
            Duel(1.8f, out var a, out var b);
            yield return null;
            a.Actions.AttackPressed = true;
            a.Fighter.Tick(M2TestWorld.Dt);  // swing starts
            a.Actions.ClearPresses();
            a.Fighter.Tick(0.5f);            // one 0.5 s hitch: windup + active + into recovery
            Assert.AreEqual(_w.Combat.maxHealth - 20f, b.Fighter.Health.Current, 1e-3f);
        }

        [UnityTest] // TC-M2-20 (regression, review finding 2)
        public IEnumerator Blocking_WhileBackingAway_KeepsFacingEnemy()
        {
            _w.Ground();
            var enemy = _w.SpawnFighter("Enemy", new Vector3(0f, 0f, 3f), 180f, _w.Sword);
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 0.05f, 0f), 0f);
            yield return null;
            _w.StepSeconds(0.3f);

            c.Actions.BlockHeld = true;
            c.MoveInput.Move = new Vector2(0f, -1f); // walk backwards (away from the enemy)
            _w.StepSeconds(1f);

            Vector3 toEnemy = enemy.Go.transform.position - c.Go.transform.position;
            toEnemy.y = 0f;
            Vector3 fwd = c.Go.transform.forward;
            fwd.y = 0f;
            Assert.Less(Vector3.Angle(fwd, toEnemy), 30f, "guard faces the enemy while moving");
        }
    }
}
