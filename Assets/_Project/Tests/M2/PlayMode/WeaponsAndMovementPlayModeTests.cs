using System.Collections;
using LacViet.Combat;
using LacViet.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace LacViet.Tests
{
    public class WeaponsAndMovementPlayModeTests
    {
        private M2TestWorld _w;

        [SetUp]
        public void SetUp() => _w = new M2TestWorld();

        [TearDown]
        public void TearDown() => _w.Dispose();

        [UnityTest] // TC-M2-10
        public IEnumerator Interact_PicksUpNearestWeapon_AndEquipsIt()
        {
            _w.Ground();
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 0.05f, 0f), 0f);
            var near = _w.Pickup(_w.Sword, new Vector3(1f, 0f, 0f));
            var spear = _w.Track(ScriptableObject.CreateInstance<WeaponConfig>());
            WeaponPresets.Spear(spear);
            _w.Pickup(spear, new Vector3(1.8f, 0f, 0f));
            yield return null;
            _w.StepSeconds(0.3f);

            c.Actions.InteractPressed = true;
            _w.Step(1);
            Assert.AreSame(_w.Sword, c.Fighter.Weapon, "nearest weapon picked up and equipped");
            Assert.IsFalse(near.isActiveAndEnabled);

            c.Actions.InteractPressed = true;
            _w.Step(1);
            Assert.AreSame(spear, c.Fighter.Weapon);
            Assert.AreEqual(2, c.Holder.Inventory.Count);

            c.Actions.SwitchWeaponPressed = true;
            _w.Step(1);
            Assert.AreSame(_w.Unarmed, c.Fighter.Weapon, "slot 2 → bare hands");
            c.Actions.SwitchWeaponPressed = true;
            _w.Step(1);
            Assert.AreSame(_w.Sword, c.Fighter.Weapon, "bare hands → slot 1");
        }

        [UnityTest] // TC-M2-10
        public IEnumerator PickupWithFullSlots_DropsEquippedWeaponInWorld()
        {
            _w.Ground();
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 0.05f, 0f), 0f);
            var w1 = _w.Track(ScriptableObject.CreateInstance<WeaponConfig>()); WeaponPresets.Saber(w1);
            var w2 = _w.Track(ScriptableObject.CreateInstance<WeaponConfig>()); WeaponPresets.Staff(w2);
            var w3 = _w.Track(ScriptableObject.CreateInstance<WeaponConfig>()); WeaponPresets.IronFan(w3);
            _w.Pickup(w1, new Vector3(0.5f, 0f, 0f));
            yield return null;
            _w.StepSeconds(0.3f);
            c.Actions.InteractPressed = true; _w.Step(1);
            _w.Pickup(w2, new Vector3(0.5f, 0f, 0f));
            c.Actions.InteractPressed = true; _w.Step(1);
            _w.Pickup(w3, new Vector3(0.5f, 0f, 0f));
            c.Actions.InteractPressed = true; _w.Step(1);

            Assert.AreSame(w3, c.Fighter.Weapon);
            bool droppedFound = false;
            foreach (var p in WeaponPickup.Active) if (p.Weapon == w2) droppedFound = true;
            Assert.IsTrue(droppedFound, "the swapped-out weapon lies on the ground");
        }

        [UnityTest] // TC-M2-11
        public IEnumerator Attacking_LocksMovement_BlockingSlowsIt()
        {
            _w.Ground();
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 0.05f, 0f), 0f);
            c.Fighter.SetWeapon(_w.Sword);
            yield return null;
            _w.StepSeconds(0.3f);

            c.MoveInput.Move = Vector2.up;
            c.Actions.AttackPressed = true;
            _w.Step(1);
            Assert.AreEqual(Vector2.zero, c.Link.Gate.Move, "no movement during windup");
            _w.StepSeconds(1f);

            c.Actions.BlockHeld = true;
            _w.Step(1);
            Assert.AreEqual(_w.Combat.blockMoveMultiplier, c.Link.Gate.Move.magnitude, 1e-4f);
            Assert.IsFalse(c.Link.Gate.SprintHeld);
        }

        [UnityTest] // TC-M2-12
        public IEnumerator Dodge_CostsStamina_AndCancelsRecovery()
        {
            _w.Ground();
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 0.05f, 0f), 0f);
            c.Fighter.SetWeapon(_w.Sword);
            yield return null;
            _w.StepSeconds(0.3f);
            c.Actions.AttackPressed = true;
            _w.StepSeconds(0.35f); // in recovery
            Assert.AreEqual(AttackPhase.Recovery, c.Fighter.AttackPhase);
            float before = c.Fighter.Stamina.Current;
            c.MoveInput.DodgePressed = true;
            _w.Step(1);
            Assert.IsTrue(c.Motor.IsDodging);
            Assert.IsFalse(c.Fighter.IsAttacking);
            Assert.AreEqual(before - _w.Combat.dodgeStaminaCost, c.Fighter.Stamina.Current, 0.5f);
        }

        [UnityTest] // TC-M2-13
        public IEnumerator KhinhCong_AirJumpGoesHigherThanNormalJump()
        {
            _w.Ground();
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 0.05f, 0f), 0f);
            yield return null;
            _w.StepSeconds(0.5f);
            float ground = c.Go.transform.position.y;
            int airJumps = 0;
            c.QingGong.AirJumped += () => airJumps++;

            c.MoveInput.JumpPressed = true;
            c.Actions.JumpHeld = true;
            _w.Step(1);
            c.Actions.JumpHeld = false;
            _w.StepSeconds(0.25f);
            c.Actions.JumpHeld = true; // press again in the air
            float apex = ground;
            for (int i = 0; i < 120; i++)
            {
                _w.Step(1);
                c.Actions.JumpHeld = false;
                apex = Mathf.Max(apex, c.Go.transform.position.y);
            }
            Assert.AreEqual(1, airJumps, "exactly one air jump");
            Assert.Greater(apex - ground, _w.Movement.jumpHeight + 0.8f);
            Assert.Less(c.QingGong.InnerPower.Current, _w.QingGongConfig.maxInnerPower);
        }

        [UnityTest] // TC-M2-13
        public IEnumerator KhinhCong_GlideCapsFallSpeed()
        {
            _w.Ground();
            var c = _w.SpawnFullCharacter("P", new Vector3(0f, 12f, 0f), 0f);
            yield return null;
            c.Actions.JumpHeld = true;
            _w.StepSeconds(1f);
            Assert.IsFalse(c.Motor.IsGrounded);
            Assert.IsTrue(c.QingGong.IsGliding);
            Assert.GreaterOrEqual(c.Motor.VerticalSpeed, -_w.QingGongConfig.glideFallSpeed - 1e-3f);

            c.Actions.JumpHeld = false;
            _w.StepSeconds(0.3f);
            Assert.Less(c.Motor.VerticalSpeed, -_w.QingGongConfig.glideFallSpeed, "releasing the button falls normally");
        }
    }
}
