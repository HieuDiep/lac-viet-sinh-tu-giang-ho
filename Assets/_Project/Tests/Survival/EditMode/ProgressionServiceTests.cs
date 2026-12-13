using System.Collections.Generic;
using LacViet.Progression;
using NUnit.Framework;

namespace LacViet.Tests
{
    /// <summary>TC-SURV-01..12: forge, refine, loadout, levels, escape banking and one-life wipe.</summary>
    public sealed class ProgressionServiceTests
    {
        [Test]
        public void NewLife_StartsWithStarterKitOnly_AndKnowsStarterBlueprints()
        {
            var s = SurvivalTestData.Service(out var store);
            Assert.AreEqual(1, s.Life.generation);
            Assert.AreEqual(30, s.Life.silver);
            Assert.AreEqual(4, s.GetMaterial(ProgressionPresets.Dong));
            Assert.AreEqual(2, s.GetMaterial(ProgressionPresets.Tre));
            Assert.AreEqual(0, s.GetMaterial(ProgressionPresets.Thep));
            Assert.AreEqual(1, s.ForgeLevel);
            Assert.AreEqual(1, s.Life.level);
            Assert.IsTrue(s.KnowsBlueprint("kiem"));
            Assert.IsTrue(s.KnowsBlueprint("con"));
            Assert.IsFalse(s.KnowsBlueprint("song_dao"));
            Assert.IsNotNull(store.Stored, "a new life is saved immediately");
        }

        [Test]
        public void StarterKit_IsEnoughForExactlyOneBronzeSword()
        {
            var s = SurvivalTestData.Service(out _);
            Assert.AreEqual(ActionResult.Ok, s.Forge("kiem", "dong", out OwnedWeapon w));
            Assert.IsNotNull(w);
            Assert.AreEqual(10, s.Life.silver);
            Assert.AreEqual(0, s.GetMaterial(ProgressionPresets.Dong));
            Assert.IsTrue(s.InLoadout(w.uid), "first forged weapons go straight into the loadout");
            Assert.AreEqual(ActionResult.NotEnough, s.CanForge("kiem", "dong"));
        }

        [Test]
        public void Forge_RespectsBlueprintKnowledge_ForgeLevel_AndArmorySize()
        {
            var s = SurvivalTestData.Service(out _);
            SurvivalTestData.MakeRich(s);
            Assert.AreEqual(ActionResult.UnknownBlueprint, s.CanForge("song_dao", "dong"));
            Assert.AreEqual(ActionResult.ForgeTooLow, s.CanForge("kiem", "sat"));
            Assert.AreEqual(ActionResult.Invalid, s.CanForge("kiem", "khong_ton_tai"));
            for (int i = 0; i < s.Config.armorySize; i++) Assert.AreEqual(ActionResult.Ok, s.Forge("con", "dong", out _));
            Assert.AreEqual(ActionResult.ArmoryFull, s.CanForge("con", "dong"));
        }

        [Test]
        public void CostMultiplier_ScalesAndRoundsUp()
        {
            var s = SurvivalTestData.Service(out _);
            SurvivalTestData.MakeRich(s, 100);
            int before = s.Life.silver;
            s.Forge("con", "dong", out _); // ×0.8: 20 silver → 16, 4 đồng → ceil(3.2) = 4
            Assert.AreEqual(before - 16, s.Life.silver);
            Assert.AreEqual(96, s.GetMaterial(ProgressionPresets.Dong));
        }

        [Test]
        public void UpgradeForge_PaysAndUnlocksNextTier_UntilMax()
        {
            var s = SurvivalTestData.Service(out _);
            Assert.AreEqual(ActionResult.NotEnough, s.UpgradeForge());
            SurvivalTestData.MakeRich(s);
            Assert.AreEqual(ActionResult.Ok, s.UpgradeForge());
            Assert.AreEqual(2, s.ForgeLevel);
            Assert.AreEqual(10000 - 120, s.Life.silver);
            Assert.AreEqual(ActionResult.Ok, s.CanForge("kiem", "sat"));
            while (!s.ForgeAtMax) Assert.AreEqual(ActionResult.Ok, s.UpgradeForge());
            Assert.AreEqual(s.Config.MaxForgeLevel, s.ForgeLevel);
            Assert.AreEqual(ActionResult.MaxLevel, s.UpgradeForge());
            Assert.IsNull(s.NextForgeCost);
        }

        [Test]
        public void Refine_IsCappedByForgeLevel_AndRaisesDamage()
        {
            var s = SurvivalTestData.Service(out _);
            SurvivalTestData.MakeRich(s);
            s.Forge("kiem", "dong", out OwnedWeapon w);
            float baseMult = s.WeaponDamageMultiplier(w);
            Assert.AreEqual(1.10f, baseMult, 1e-4f);
            Assert.AreEqual(ActionResult.Ok, s.Refine(w.uid));
            Assert.AreEqual(ActionResult.Ok, s.Refine(w.uid));
            Assert.AreEqual(2, w.refine);
            Assert.AreEqual(ActionResult.ForgeTooLow, s.Refine(w.uid), "cap = forge level 1 × 2");
            Assert.AreEqual(1.10f * 1.12f, s.WeaponDamageMultiplier(w), 1e-4f);
            Assert.AreEqual("Kiếm Đồng +2", s.WeaponName(w));
            s.UpgradeForge();
            Assert.AreEqual(ActionResult.Ok, s.Refine(w.uid));
        }

        [Test]
        public void RefineCost_GrowsWithLevel_AndUsesTierMaterial()
        {
            var s = SurvivalTestData.Service(out _);
            var w = new OwnedWeapon { uid = 99, blueprintId = "kiem", tierId = "sat", refine = 2 };
            Cost c = s.RefineCost(w);
            Assert.AreEqual(90, c.silver);
            Assert.AreEqual(ProgressionPresets.Sat, c.materials[0].materialId);
            Assert.AreEqual(6, c.materials[0].amount);
        }

        [Test]
        public void Loadout_LimitedToSlots_AndToggles()
        {
            var s = SurvivalTestData.Service(out _);
            SurvivalTestData.MakeRich(s);
            s.Forge("kiem", "dong", out var a);
            s.Forge("kiem", "dong", out var b);
            s.Forge("con", "dong", out var c);
            Assert.IsTrue(s.InLoadout(a.uid) && s.InLoadout(b.uid));
            Assert.IsFalse(s.InLoadout(c.uid));
            Assert.AreEqual(ActionResult.LoadoutFull, s.ToggleLoadout(c.uid));
            Assert.AreEqual(ActionResult.Ok, s.ToggleLoadout(a.uid));
            Assert.AreEqual(ActionResult.Ok, s.ToggleLoadout(c.uid));
            CollectionAssert.AreEquivalent(new[] { b.uid, c.uid }, s.Life.loadout);
        }

        [Test]
        public void Salvage_ReturnsHalfMaterials_AndFreesSlot()
        {
            var s = SurvivalTestData.Service(out _);
            s.Forge("kiem", "dong", out var w); // uses 4 đồng + 2 tre
            Assert.AreEqual(ActionResult.Ok, s.Salvage(w.uid));
            Assert.AreEqual(2, s.GetMaterial(ProgressionPresets.Dong));
            Assert.AreEqual(1, s.GetMaterial(ProgressionPresets.Tre));
            Assert.AreEqual(0, s.Life.weapons.Count);
            Assert.AreEqual(0, s.Life.loadout.Count);
        }

        [Test]
        public void Escape_BanksLoot_XpLevelsUp_AndLearnsScrollBlueprint()
        {
            var s = SurvivalTestData.Service(out var store);
            s.Forge("kiem", "dong", out var sword);
            List<OwnedWeapon> carried = s.BeginMatch();
            Assert.AreEqual(1, carried.Count);
            Assert.IsTrue(store.Stored.life.inMatch, "in-match flag is saved before play");

            var loot = new MatchLoot();
            var bundle = new LootBundle { Silver = 50, Xp = 100, Scrolls = 1 };
            bundle.AddMaterial(ProgressionPresets.Sat, 3);
            loot.Add(bundle);
            loot.AddKill(false);
            loot.AddKill(true);

            ExtractionReport r = s.CompleteMatch(loot, false, new[] { sword.uid });
            Assert.IsFalse(s.Life.inMatch);
            Assert.AreEqual(10 + 50 + 25 + 40, s.Life.silver, "start 10 after forging + loot + bot kill + escape");
            Assert.AreEqual(3, s.GetMaterial(ProgressionPresets.Sat));
            Assert.AreEqual(2, s.Life.level, "100 + 60 XP passes the 100 XP threshold once");
            Assert.AreEqual(1, r.LevelsGained);
            Assert.AreEqual(60, s.Life.xp);
            Assert.AreEqual(1, s.Life.pendingTalentPicks);
            Assert.AreEqual(1, r.LearnedBlueprints.Count);
            Assert.IsTrue(s.KnowsBlueprint(r.LearnedBlueprints[0]));
            Assert.AreEqual(1, s.Life.matchesSurvived);
            Assert.AreEqual(1, s.Life.kills);
            Assert.AreEqual(1, s.Life.beastKills);
            Assert.IsNotNull(s.FindWeapon(sword.uid));
        }

        [Test]
        public void Escape_LosesCarriedWeaponsThatWereDropped()
        {
            var s = SurvivalTestData.Service(out _);
            SurvivalTestData.MakeRich(s);
            s.Forge("kiem", "dong", out var a);
            s.Forge("con", "dong", out var b);
            s.BeginMatch();
            ExtractionReport r = s.CompleteMatch(new MatchLoot(), true, new[] { b.uid });
            CollectionAssert.AreEqual(new[] { a.uid }, r.LostWeaponUids);
            Assert.IsNull(s.FindWeapon(a.uid));
            Assert.IsNotNull(s.FindWeapon(b.uid));
            Assert.AreEqual(10000 - 20 - 16 + 40 + 100, s.Life.silver, "escape + full-clear bonus");
        }

        [Test]
        public void Death_WipesTheWholeLife_KeepsOnlyBlueprintsAndRecords()
        {
            var s = SurvivalTestData.Service(out var store);
            SurvivalTestData.MakeRich(s);
            s.UpgradeForge();
            s.Forge("kiem", "sat", out _);
            s.Legacy.knownBlueprints.Add("song_dao");
            s.BeginMatch();
            var loot = new MatchLoot();
            loot.Add(new LootBundle { Xp = 1000 });
            s.CompleteMatch(loot, false, null);
            int levelReached = s.Life.level;
            s.BeginMatch();

            LifeLostReport report = s.Die();
            Assert.AreEqual(DeathCause.Killed, report.Cause);
            Assert.AreEqual(1, report.Generation);
            Assert.AreEqual(2, report.ForgeLevel);
            Assert.AreEqual(1, report.Weapons);

            Assert.AreEqual(2, s.Life.generation, "a new life begins");
            Assert.AreEqual(30, s.Life.silver, "back to the starter kit");
            Assert.AreEqual(0, s.GetMaterial(ProgressionPresets.Sat));
            Assert.AreEqual(1, s.ForgeLevel);
            Assert.AreEqual(1, s.Life.level);
            Assert.AreEqual(0, s.Life.weapons.Count);
            Assert.AreEqual(0, s.Life.talents.Count);
            Assert.AreEqual(0, s.Life.pendingTalentPicks);
            Assert.IsFalse(s.Life.inMatch);
            Assert.IsTrue(s.KnowsBlueprint("song_dao"), "blueprint knowledge is the legacy");
            Assert.AreEqual(1, s.Legacy.deaths);
            Assert.AreEqual(levelReached, s.Legacy.bestLevel);
            Assert.AreEqual(1, s.Legacy.bestMatchesSurvived);
            Assert.AreEqual(2, store.Stored.life.generation, "the wipe is saved at once");
        }

        [Test]
        public void QuittingMidMatch_CountsAsDeath_OnNextLoad()
        {
            var store = new MemoryProfileStore();
            var cfg = SurvivalTestData.Progression();
            var s = new ProgressionService(cfg, store);
            SurvivalTestData.MakeRich(s);
            s.Forge("kiem", "dong", out _);
            s.BeginMatch();

            var reopened = new ProgressionService(cfg, store); // app killed, opened again
            Assert.IsNotNull(reopened.LastLifeLost);
            Assert.AreEqual(DeathCause.Abandoned, reopened.LastLifeLost.Cause);
            Assert.AreEqual(2, reopened.Life.generation);
            Assert.AreEqual(0, reopened.Life.weapons.Count);
        }

        [Test]
        public void QuittingMidMatch_IsForgiven_WhenConfigSaysSo()
        {
            var store = new MemoryProfileStore();
            var cfg = SurvivalTestData.Progression();
            cfg.abandonCountsAsDeath = false;
            var s = new ProgressionService(cfg, store);
            s.Forge("kiem", "dong", out _);
            s.BeginMatch();
            var reopened = new ProgressionService(cfg, store);
            Assert.IsNull(reopened.LastLifeLost);
            Assert.AreEqual(1, reopened.Life.generation);
            Assert.AreEqual(1, reopened.Life.weapons.Count);
            Assert.IsFalse(reopened.Life.inMatch);
        }

        [Test]
        public void ForgeActions_AreRefused_WhileInMatch()
        {
            var s = SurvivalTestData.Service(out _);
            SurvivalTestData.MakeRich(s);
            s.Forge("kiem", "dong", out var w);
            s.BeginMatch();
            Assert.AreEqual(ActionResult.InMatch, s.UpgradeForge());
            Assert.AreEqual(ActionResult.InMatch, s.CanForge("kiem", "dong"));
            Assert.AreEqual(ActionResult.InMatch, s.Refine(w.uid));
            Assert.AreEqual(ActionResult.InMatch, s.ToggleLoadout(w.uid));
            Assert.AreEqual(ActionResult.InMatch, s.Salvage(w.uid));
        }

        [Test]
        public void Talents_OfferDistinctChoices_StableUntilChosen_AndApplyStats()
        {
            var s = SurvivalTestData.Service(out _);
            s.BeginMatch();
            var loot = new MatchLoot();
            loot.Add(new LootBundle { Xp = 100 + 130 }); // exactly two levels
            s.CompleteMatch(loot, false, null);
            Assert.AreEqual(3, s.Life.level);
            Assert.AreEqual(2, s.Life.pendingTalentPicks);

            var offered = new List<string>(s.OfferedTalents);
            Assert.AreEqual(3, offered.Count);
            CollectionAssert.AllItemsAreUnique(offered);
            CollectionAssert.AreEqual(offered, new List<string>(s.OfferedTalents), "re-reading does not re-roll");

            TalentDef picked = s.Config.FindTalent(offered[1]);
            Assert.AreEqual(ActionResult.Ok, s.ChooseTalent(1));
            Assert.AreEqual(picked.amount, s.StatBonus(picked.stat), 1e-4f);
            Assert.AreEqual(1, s.Life.pendingTalentPicks);
            Assert.AreEqual(ActionResult.Invalid, s.ChooseTalent(7));
            s.ChooseTalent(0);
            Assert.AreEqual(0, s.Life.pendingTalentPicks);
            Assert.AreEqual(ActionResult.Invalid, s.ChooseTalent(0));
        }

        [Test]
        public void DamageTalent_MultipliesForgedAndBareHands()
        {
            var s = SurvivalTestData.Service(out _);
            s.Life.talents.Add("luc_tay");
            s.Life.talents.Add("dai_luc");
            Assert.AreEqual(1.13f, s.BareHandsDamageMultiplier, 1e-4f);
            var w = new OwnedWeapon { blueprintId = "kiem", tierId = "dong", refine = 0 };
            Assert.AreEqual(1.10f * 1.13f, s.WeaponDamageMultiplier(w), 1e-4f);
        }

        [Test]
        public void Level_StopsAtMax()
        {
            var cfg = SurvivalTestData.Progression();
            cfg.maxLevel = 3;
            var s = SurvivalTestData.Service(out _, cfg);
            s.BeginMatch();
            var loot = new MatchLoot();
            loot.Add(new LootBundle { Xp = 100000 });
            s.CompleteMatch(loot, false, null);
            Assert.AreEqual(3, s.Life.level);
            Assert.AreEqual(0, s.Life.xp);
            Assert.IsTrue(s.AtMaxLevel);
        }

        [Test]
        public void ScrollWithNothingLeftToLearn_IsSoldForSilver()
        {
            var s = SurvivalTestData.Service(out _);
            foreach (var b in s.Config.blueprints) if (!s.KnowsBlueprint(b.id)) s.Legacy.knownBlueprints.Add(b.id);
            s.BeginMatch();
            int before = s.Life.silver;
            var loot = new MatchLoot();
            loot.Add(new LootBundle { Scrolls = 1 });
            ExtractionReport r = s.CompleteMatch(loot, false, null);
            Assert.AreEqual(0, r.LearnedBlueprints.Count);
            Assert.AreEqual(before + 40 + 40, s.Life.silver);
        }

        [Test]
        public void CorruptOrPartialSave_IsRepaired()
        {
            var store = new MemoryProfileStore { Stored = new SaveData { life = new LifeData { forgeLevel = 99, level = 0, materials = null, loadout = new List<int> { 42 } }, legacy = new LegacyData { knownBlueprints = null } } };
            var s = new ProgressionService(SurvivalTestData.Progression(), store);
            Assert.AreEqual(s.Config.MaxForgeLevel, s.ForgeLevel);
            Assert.AreEqual(1, s.Life.level);
            Assert.AreEqual(0, s.Life.loadout.Count, "loadout entries without a weapon are dropped");
            Assert.IsTrue(s.KnowsBlueprint("kiem"));
        }
    }
}
