using System;
using LacViet.Combat;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LacViet.Tests
{
    public class CombatConfigTests
    {
        [Test]
        public void DefaultConfigs_AreValid()
        {
            var combat = ScriptableObject.CreateInstance<CombatConfig>();
            var qg = ScriptableObject.CreateInstance<QingGongConfig>();
            var weapon = ScriptableObject.CreateInstance<WeaponConfig>();
            CollectionAssert.IsEmpty(combat.Validate());
            CollectionAssert.IsEmpty(qg.Validate());
            CollectionAssert.IsEmpty(weapon.Validate());
            Object.DestroyImmediate(combat);
            Object.DestroyImmediate(qg);
            Object.DestroyImmediate(weapon);
        }

        [Test]
        public void AllWeaponPresets_AreValidAndDistinct()
        {
            Action<WeaponConfig>[] presets =
            {
                WeaponPresets.Unarmed, WeaponPresets.Sword, WeaponPresets.Saber, WeaponPresets.Spear,
                WeaponPresets.Staff, WeaponPresets.DualBlades, WeaponPresets.IronFan,
            };
            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var preset in presets)
            {
                var w = ScriptableObject.CreateInstance<WeaponConfig>();
                preset(w);
                CollectionAssert.IsEmpty(w.Validate(), w.weaponId);
                Assert.That(w.ComboLength, Is.InRange(3, 5), w.weaponId + ": GAME_DESIGN asks for 3–5 step combos");
                Assert.IsTrue(ids.Add(w.weaponId), "duplicate weapon id " + w.weaponId);
                Object.DestroyImmediate(w);
            }
            Assert.AreEqual(7, ids.Count);
        }

        [Test]
        public void Validate_CatchesBadNumbers()
        {
            var combat = ScriptableObject.CreateInstance<CombatConfig>();
            combat.startArmor = combat.maxArmor + 1f;
            combat.heavyBlockDamageReduction = 0.9f;
            combat.blockDamageReduction = 0.5f;
            Assert.AreEqual(2, combat.Validate().Count);

            var w = ScriptableObject.CreateInstance<WeaponConfig>();
            w.combo = new AttackData[0];
            Assert.IsNotEmpty(w.Validate());
            Object.DestroyImmediate(combat);
            Object.DestroyImmediate(w);
        }
    }
}
