using System;
using LacViet.Beasts;
using LacViet.Combat;
using LacViet.Player;
using LacViet.Progression;
using NUnit.Framework;
using UnityEngine;

namespace LacViet.Tests
{
    public sealed class LootAndConfigTests
    {
        [Test]
        public void DefaultProgressionConfig_IsValid()
        {
            var errors = SurvivalTestData.Progression().Validate();
            Assert.IsEmpty(errors, string.Join("; ", errors));
        }

        [Test]
        public void Validate_CatchesUnknownMaterialAndMissingStarter()
        {
            var c = SurvivalTestData.Progression();
            c.tiers[0].forgeCost = new Cost(10, new MaterialAmount("vang", 1));
            foreach (var b in c.blueprints) b.knownFromStart = false;
            var errors = c.Validate();
            Assert.IsTrue(errors.Exists(e => e.Contains("vang")));
            Assert.IsTrue(errors.Exists(e => e.Contains("known from the start")));
        }

        [Test]
        public void XpCurve_GrowsGeometrically()
        {
            var c = SurvivalTestData.Progression();
            Assert.AreEqual(100, c.XpToNext(1));
            Assert.AreEqual(130, c.XpToNext(2));
            Assert.AreEqual(169, c.XpToNext(3));
            Assert.Greater(c.XpToNext(20), c.XpToNext(19));
        }

        [Test]
        public void TierDamage_IncreasesWithForgeRequirement()
        {
            var c = SurvivalTestData.Progression();
            for (int i = 1; i < c.tiers.Length; i++)
            {
                Assert.Greater(c.tiers[i].damageMultiplier, c.tiers[i - 1].damageMultiplier);
                Assert.GreaterOrEqual(c.tiers[i].requiredForgeLevel, c.tiers[i - 1].requiredForgeLevel);
            }
        }

        [Test]
        public void LootRoller_IsDeterministic_AndWithinBounds()
        {
            var table = SurvivalTestData.Progression().botLoot;
            for (int seed = 0; seed < 200; seed++)
            {
                LootBundle a = LootRoller.Roll(table, new System.Random(seed));
                LootBundle b = LootRoller.Roll(table, new System.Random(seed));
                Assert.AreEqual(a.Silver, b.Silver);
                Assert.AreEqual(a.Materials.Count, b.Materials.Count);
                Assert.That(a.Silver, Is.InRange(table.silverMin, table.silverMax));
                int total = 0;
                foreach (var m in a.Materials) total += m.amount;
                Assert.That(total, Is.InRange(table.rolls, table.rolls * 3), "2 rolls of 1..3 each");
                Assert.That(a.Scrolls, Is.InRange(0, 1));
            }
        }

        [Test]
        public void LootRoller_RespectsWeights()
        {
            var table = new LootTable
            {
                rolls = 1,
                entries = new[]
                {
                    new LootEntry { materialId = "a", min = 1, max = 1, weight = 90f },
                    new LootEntry { materialId = "b", min = 1, max = 1, weight = 10f },
                },
            };
            var rng = new System.Random(3);
            int a = 0;
            const int n = 4000;
            for (int i = 0; i < n; i++) a += LootRoller.Roll(table, rng).MaterialCount("a");
            Assert.That(a / (float)n, Is.InRange(0.86f, 0.94f));
        }

        [Test]
        public void LootBundle_MergesStacks()
        {
            var x = new LootBundle { Silver = 5 };
            x.AddMaterial("sat", 2);
            var y = new LootBundle { Silver = 3, Xp = 7, Scrolls = 1 };
            y.AddMaterial("sat", 1);
            y.AddMaterial("tre", 4);
            x.Add(y);
            Assert.AreEqual(8, x.Silver);
            Assert.AreEqual(7, x.Xp);
            Assert.AreEqual(1, x.Scrolls);
            Assert.AreEqual(3, x.MaterialCount("sat"));
            Assert.AreEqual(4, x.MaterialCount("tre"));
            Assert.AreEqual(2, x.Materials.Count);
        }

        [Test]
        public void MatchLoot_RaisesChanged()
        {
            var loot = new MatchLoot();
            int changes = 0;
            loot.Changed += () => changes++;
            loot.Add(new LootBundle());          // empty: ignored
            loot.Add(new LootBundle { Silver = 1 });
            loot.AddKill(true);
            Assert.AreEqual(2, changes);
            Assert.AreEqual(1, loot.BeastKills);
        }

        [Test]
        public void BeastPresets_AreValid_AndUseKnownMaterials()
        {
            var prog = SurvivalTestData.Progression();
            var mats = new System.Collections.Generic.HashSet<string>();
            foreach (var m in prog.materials) mats.Add(m.id);
            foreach (string id in BeastPresets.Ids)
            {
                var b = ScriptableObject.CreateInstance<BeastConfig>();
                BeastPresets.Apply(id, b, ScriptableObject.CreateInstance<WeaponConfig>(), ScriptableObject.CreateInstance<CombatConfig>(),
                    ScriptableObject.CreateInstance<MovementConfig>());
                var errors = b.Validate();
                Assert.IsEmpty(errors, id + ": " + string.Join("; ", errors));
                Assert.IsEmpty(b.attack.Validate(), id + " attack");
                var e = new System.Collections.Generic.List<string>();
                ProgressionConfig.CheckTable(b.loot, id, mats, e);
                Assert.IsEmpty(e, string.Join("; ", e));
                Assert.Greater(b.xpReward, 0);
            }
        }

        [Test]
        public void Boss_IsWorthMoreThanEveryNormalBeast()
        {
            int bossXp = 0, maxNormal = 0;
            foreach (string id in BeastPresets.Ids)
            {
                var b = ScriptableObject.CreateInstance<BeastConfig>();
                BeastPresets.Apply(id, b, ScriptableObject.CreateInstance<WeaponConfig>(), ScriptableObject.CreateInstance<CombatConfig>(),
                    ScriptableObject.CreateInstance<MovementConfig>());
                if (b.isBoss) bossXp = Math.Max(bossXp, b.xpReward);
                else maxNormal = Math.Max(maxNormal, b.xpReward);
            }
            Assert.Greater(bossXp, maxNormal * 3);
        }
    }
}
