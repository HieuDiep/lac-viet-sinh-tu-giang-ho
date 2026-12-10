using LacViet.Combat;
using LacViet.Weapons;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public class QingGongAndInventoryTests
    {
        private const float Dt = CombatTestData.Dt;

        [Test]
        public void AirJump_NeedsMinAirTime_LimitedCount_CostsPower()
        {
            var cfg = CombatTestData.QingGong();
            var s = new QingGongState(cfg);

            QingGongOutput o = s.Tick(Dt, false, true, true, 5f);
            Assert.AreEqual(0f, o.LaunchSpeed, "too soon after leaving the ground (coyote-time jumps)");

            for (int i = 0; i < 12; i++) s.Tick(Dt, false, false, false, 2f);
            o = s.Tick(Dt, false, true, true, 1f);
            Assert.AreEqual(cfg.airJumpVelocity, o.LaunchSpeed, 1e-4f);
            Assert.AreEqual(70f, s.Power.Current, 1e-3f);

            o = s.Tick(Dt, false, true, true, 3f);
            Assert.AreEqual(0f, o.LaunchSpeed, "only one air jump");

            s.Tick(Dt, true, false, false, 0f); // landed
            Assert.AreEqual(0, s.AirJumpsUsed);
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void AirJump_FailsWithoutPower()
        {
            var cfg = CombatTestData.QingGong();
            var s = new QingGongState(cfg);
            s.Power.Spend(80f);
            for (int i = 0; i < 12; i++) s.Tick(Dt, false, false, false, 0f);
            Assert.AreEqual(0f, s.Tick(Dt, false, true, true, 0f).LaunchSpeed);
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Glide_OnlyWhileHoldingAndFalling_DrainsAndStopsWhenEmpty()
        {
            var cfg = CombatTestData.QingGong();
            var s = new QingGongState(cfg);
            Assert.IsFalse(s.Tick(Dt, false, false, true, 3f).Gliding, "rising: no glide");
            Assert.IsFalse(s.Tick(Dt, false, false, false, -3f).Gliding, "not held: no glide");
            Assert.IsTrue(s.Tick(Dt, false, false, true, -3f).Gliding);

            float before = s.Power.Current;
            for (int i = 0; i < 60; i++) s.Tick(Dt, false, false, true, -2f);
            Assert.AreEqual(before - cfg.glideCostPerSecond, s.Power.Current, 0.5f);

            for (int i = 0; i < 600; i++) s.Tick(Dt, false, false, true, -2f);
            Assert.IsTrue(s.Power.IsEmpty);
            Assert.IsFalse(s.Tick(Dt, false, false, true, -2f).Gliding);
            Object.DestroyImmediate(cfg);
        }

        [Test]
        public void Inventory_FillsSlotsThenSwapsEquipped()
        {
            var a = CombatTestData.Weapon();
            var b = CombatTestData.Weapon();
            var c = CombatTestData.Weapon();
            var inv = new WeaponInventory(2);

            Assert.IsNull(inv.Equipped, "bare hands at start");
            Assert.IsNull(inv.Add(a));
            Assert.AreSame(a, inv.Equipped);
            Assert.IsNull(inv.Add(b));
            Assert.AreSame(b, inv.Equipped);
            Assert.AreEqual(2, inv.Count);

            WeaponConfig dropped = inv.Add(c);
            Assert.AreSame(b, dropped, "full: the equipped weapon is swapped out");
            Assert.AreSame(c, inv.Equipped);
            Assert.AreSame(a, inv.GetSlot(0));

            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
            Object.DestroyImmediate(c);
        }

        [Test]
        public void Inventory_CycleGoesThroughSlotsAndBareHands()
        {
            var a = CombatTestData.Weapon();
            var inv = new WeaponInventory(2);
            Assert.IsFalse(inv.CycleNext(), "nothing to switch to");
            inv.Add(a);                       // slot 0 equipped
            Assert.IsTrue(inv.CycleNext());   // slot 1 empty → bare hands
            Assert.AreEqual(-1, inv.EquippedSlot);
            Assert.IsTrue(inv.CycleNext());
            Assert.AreEqual(0, inv.EquippedSlot);

            Assert.AreSame(a, inv.DropEquipped());
            Assert.AreEqual(-1, inv.EquippedSlot);
            Assert.AreEqual(0, inv.Count);
            Object.DestroyImmediate(a);
        }
    }
}
