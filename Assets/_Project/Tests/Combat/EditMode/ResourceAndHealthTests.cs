using LacViet.Combat;
using NUnit.Framework;

namespace LacViet.Tests
{
    public class ResourceAndHealthTests
    {
        [Test]
        public void ResourcePool_TrySpend_FailsWhenNotEnough()
        {
            var p = new ResourcePool(50f, 10f, 1f);
            Assert.IsTrue(p.TrySpend(30f));
            Assert.IsFalse(p.TrySpend(30f));
            Assert.AreEqual(20f, p.Current, 1e-4f);
        }

        [Test]
        public void ResourcePool_RegenWaitsForDelay()
        {
            var p = new ResourcePool(100f, 10f, 1f);
            p.Spend(50f);
            p.Tick(0.5f);
            Assert.AreEqual(50f, p.Current, 1e-4f, "no regen during delay");
            p.Tick(1.0f); // 0.5 s of delay left, 0.5 s of regen
            Assert.AreEqual(55f, p.Current, 1e-3f);
            p.Tick(100f);
            Assert.AreEqual(100f, p.Current, 1e-4f, "clamped at max");
        }

        [Test]
        public void ResourcePool_SpendClampsAtZero()
        {
            var p = new ResourcePool(10f, 0f, 0f);
            p.Spend(25f);
            Assert.AreEqual(0f, p.Current);
            Assert.IsTrue(p.IsEmpty);
        }

        [Test]
        public void Health_ArmorAbsorbsFractionUntilDepleted()
        {
            var h = new Health(100f, 50f, 10f, 0.5f);
            float lost = h.ApplyDamage(30f); // armour absorbs min(10, 15) = 10
            Assert.AreEqual(20f, lost, 1e-4f);
            Assert.AreEqual(0f, h.Armor, 1e-4f);
            Assert.AreEqual(80f, h.Current, 1e-4f);
            h.ApplyDamage(30f);
            Assert.AreEqual(50f, h.Current, 1e-4f, "no armour left: full damage");
        }

        [Test]
        public void Health_BypassArmor()
        {
            var h = new Health(100f, 50f, 50f, 0.5f);
            h.ApplyDamage(20f, true);
            Assert.AreEqual(80f, h.Current, 1e-4f);
            Assert.AreEqual(50f, h.Armor, 1e-4f);
        }

        [Test]
        public void Health_DiesAtZeroAndIgnoresFurtherDamageAndHealing()
        {
            var h = new Health(100f, 0f, 0f, 0.5f);
            h.ApplyDamage(150f);
            Assert.IsFalse(h.IsAlive);
            Assert.AreEqual(0f, h.Current);
            Assert.AreEqual(0f, h.ApplyDamage(10f));
            h.Heal(50f);
            Assert.IsFalse(h.IsAlive, "the dead are not healed");
            h.Reset(0f);
            Assert.IsTrue(h.IsAlive);
            Assert.AreEqual(100f, h.Current);
        }
    }
}
