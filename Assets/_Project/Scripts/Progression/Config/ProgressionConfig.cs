using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Progression
{
    /// <summary>
    /// Every balance number of the one-life survival loop (GAME_DESIGN §11): materials, forge levels, weapon tiers,
    /// blueprints, refining, levels/talents, rewards and drop tables. Logic code holds no balance numbers.
    /// Defaults come from <see cref="ProgressionPresets.ApplyDefaults"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Progression Config", fileName = "ProgressionConfig")]
    public sealed class ProgressionConfig : ScriptableObject
    {
        [Header("Materials & forge")]
        public MaterialDef[] materials = new MaterialDef[0];
        [Tooltip("Index 0 = level 1 (free, starting forge). Entry i holds the price of reaching level i+1.")]
        public ForgeLevelDef[] forgeLevels = new ForgeLevelDef[0];
        public WeaponTierDef[] tiers = new WeaponTierDef[0];
        public BlueprintDef[] blueprints = new BlueprintDef[0];
        [Tooltip("Most forged weapons kept in the armoury (kho binh khí).")]
        [Min(1)] public int armorySize = 6;
        [Tooltip("Forged weapons carried into a match. Should match CombatConfig.weaponSlots.")]
        [Min(1)] public int loadoutSlots = 2;

        [Header("Refining (tinh luyện)")]
        [Tooltip("Damage added per refine level (0.06 = +6%).")]
        [Min(0f)] public float refineDamagePerLevel = 0.06f;
        [Tooltip("Highest refine level = forge level × this.")]
        [Min(1)] public int refineCapPerForgeLevel = 2;
        [Tooltip("Refining to level n costs silver × n.")]
        [Min(0)] public int refineSilverBase = 30;
        [Tooltip("Refining to level n costs this many of the tier's refine material × n.")]
        [Min(0)] public int refineMaterialBase = 2;

        [Header("Levels & talents (tu luyện)")]
        [Min(1)] public int maxLevel = 30;
        [Tooltip("XP from level 1 to 2.")]
        [Min(1)] public int xpBase = 100;
        [Tooltip("Each next level needs this much more XP (multiplier).")]
        [Min(1f)] public float xpGrowth = 1.3f;
        [Tooltip("Talents offered per level-up pick.")]
        [Min(1)] public int talentChoices = 3;
        public TalentDef[] talents = new TalentDef[0];

        [Header("New life (đời mới)")]
        [Tooltip("What a brand new character starts with. Everything else starts at zero.")]
        public Cost startingKit = new Cost();
        [Tooltip("Quitting the app during a match counts as dying (no save-scumming).")]
        public bool abandonCountsAsDeath = true;

        [Header("Match rewards")]
        [Min(0)] public int silverPerBotKill = 25;
        [Min(0)] public int xpPerBotKill = 60;
        [Tooltip("Silver for reaching the escape boat alive.")]
        [Min(0)] public int extractSilver = 40;
        [Tooltip("Extra silver when every rival was defeated before escaping.")]
        [Min(0)] public int clearBonusSilver = 100;
        [Tooltip("What a defeated rival hiệp khách drops.")]
        public LootTable botLoot = new LootTable();
        [Tooltip("What a supply cache (rương) in the arena holds.")]
        public LootTable cacheLoot = new LootTable();

        [Header("Escape boat (thuyền thoát hiểm)")]
        [Tooltip("Seconds after the match starts before the escape boat can be used.")]
        [Min(0f)] public float extractionOpensAfter = 90f;
        [Tooltip("Seconds the player must stay on the boat to escape.")]
        [Min(0.1f)] public float extractionHoldSeconds = 5f;
        [Min(0.5f)] public float extractionRadius = 3f;

        // ---------------- Lookups (small arrays, linear search is fine) ----------------

        public int MaxForgeLevel => Mathf.Max(1, forgeLevels != null ? forgeLevels.Length : 1);

        public MaterialDef FindMaterial(string id)
        {
            if (materials != null) foreach (var m in materials) if (m != null && m.id == id) return m;
            return null;
        }

        public string MaterialName(string id)
        {
            MaterialDef m = FindMaterial(id);
            return m != null && !string.IsNullOrEmpty(m.displayName) ? m.displayName : id;
        }

        public WeaponTierDef FindTier(string id)
        {
            if (tiers != null) foreach (var t in tiers) if (t != null && t.id == id) return t;
            return null;
        }

        public BlueprintDef FindBlueprint(string id)
        {
            if (blueprints != null) foreach (var b in blueprints) if (b != null && b.id == id) return b;
            return null;
        }

        public TalentDef FindTalent(string id)
        {
            if (talents != null) foreach (var t in talents) if (t != null && t.id == id) return t;
            return null;
        }

        /// <summary>XP needed to go from <paramref name="level"/> to level+1.</summary>
        public int XpToNext(int level)
        {
            double xp = xpBase * System.Math.Pow(xpGrowth, System.Math.Max(0, level - 1));
            return (int)System.Math.Round(xp);
        }

        public List<string> Validate()
        {
            var e = new List<string>();
            var matIds = new HashSet<string>();
            if (materials == null || materials.Length == 0) e.Add("no materials");
            else foreach (var m in materials)
                {
                    if (m == null || string.IsNullOrEmpty(m.id)) { e.Add("material without id"); continue; }
                    if (!matIds.Add(m.id)) e.Add("duplicate material " + m.id);
                }

            if (forgeLevels == null || forgeLevels.Length == 0) e.Add("forgeLevels needs at least level 1");
            else for (int i = 1; i < forgeLevels.Length; i++) CheckCost(forgeLevels[i]?.upgradeCost, "forgeLevels[" + i + "]", matIds, e);

            if (tiers == null || tiers.Length == 0) e.Add("no weapon tiers");
            else foreach (var t in tiers)
                {
                    if (t == null || string.IsNullOrEmpty(t.id)) { e.Add("tier without id"); continue; }
                    if (t.requiredForgeLevel < 1 || t.requiredForgeLevel > MaxForgeLevel) e.Add("tier " + t.id + " requires an unreachable forge level");
                    if (t.damageMultiplier <= 0f) e.Add("tier " + t.id + " damageMultiplier must be > 0");
                    if (!matIds.Contains(t.refineMaterialId)) e.Add("tier " + t.id + " refineMaterialId unknown");
                    CheckCost(t.forgeCost, "tier " + t.id, matIds, e);
                }

            bool anyStarter = false;
            if (blueprints == null || blueprints.Length == 0) e.Add("no blueprints");
            else foreach (var b in blueprints)
                {
                    if (b == null || string.IsNullOrEmpty(b.id)) { e.Add("blueprint without id"); continue; }
                    if (b.costMultiplier <= 0f) e.Add("blueprint " + b.id + " costMultiplier must be > 0");
                    anyStarter |= b.knownFromStart;
                }
            if (!anyStarter) e.Add("at least one blueprint must be known from the start");

            if (talents == null || talents.Length < talentChoices) e.Add("need at least talentChoices talents");
            else foreach (var t in talents)
                    if (t == null || string.IsNullOrEmpty(t.id) || t.amount <= 0f) e.Add("invalid talent");

            CheckCost(startingKit, "startingKit", matIds, e);
            CheckTable(botLoot, "botLoot", matIds, e);
            CheckTable(cacheLoot, "cacheLoot", matIds, e);
            if (loadoutSlots > armorySize) e.Add("loadoutSlots must be <= armorySize");
            return e;
        }

        public static void CheckCost(Cost c, string label, HashSet<string> matIds, List<string> e)
        {
            if (c == null) { e.Add(label + ": cost missing"); return; }
            if (c.silver < 0) e.Add(label + ": negative silver");
            if (c.materials != null)
                foreach (var m in c.materials)
                {
                    if (!matIds.Contains(m.materialId)) e.Add(label + ": unknown material " + m.materialId);
                    if (m.amount <= 0) e.Add(label + ": material amount must be > 0");
                }
        }

        public static void CheckTable(LootTable t, string label, HashSet<string> matIds, List<string> e)
        {
            if (t == null) { e.Add(label + ": missing"); return; }
            if (t.rolls < 0) e.Add(label + ": rolls < 0");
            if (t.silverMax < t.silverMin) e.Add(label + ": silverMax < silverMin");
            if (t.scrollChance < 0f || t.scrollChance > 1f) e.Add(label + ": scrollChance outside [0,1]");
            if (t.entries != null)
                foreach (var x in t.entries)
                {
                    if (x == null || !matIds.Contains(x.materialId)) { e.Add(label + ": unknown material"); continue; }
                    if (x.min < 0 || x.max < x.min) e.Add(label + ": bad min/max for " + x.materialId);
                    if (x.weight <= 0f) e.Add(label + ": weight must be > 0 for " + x.materialId);
                }
        }
    }
}
