using LacViet.Combat;

namespace LacViet.Progression
{
    /// <summary>
    /// Starting balance for <see cref="ProgressionConfig"/>. Used once by the scene builder to create the asset and by
    /// tests; after that the asset is tuned by hand (never overwritten).
    /// </summary>
    public static class ProgressionPresets
    {
        public const string Tre = "tre";
        public const string GoLim = "go_lim";
        public const string Dong = "dong";
        public const string Sat = "sat";
        public const string Thep = "thep";
        public const string HuyenThiet = "huyen_thiet";

        private static MaterialAmount M(string id, int n) => new MaterialAmount(id, n);

        /// <param name="weapons">Base weapons in blueprint order: kiếm, đao, thương, côn, song đao, quạt sắt (entries may be null in tests).</param>
        public static void ApplyDefaults(ProgressionConfig c, WeaponConfig[] weapons = null)
        {
            c.materials = new[]
            {
                new MaterialDef { id = Tre, displayName = "Tre", description = "Tre đằng ngà, làm cán và chuôi." },
                new MaterialDef { id = GoLim, displayName = "Gỗ lim", description = "Gỗ lim rắn, làm cán thương, côn." },
                new MaterialDef { id = Dong, displayName = "Đồng", description = "Đồng thau, nghề đúc từ thời trống đồng." },
                new MaterialDef { id = Sat, displayName = "Sắt", description = "Sắt quặng, rèn được ở lò cấp 2." },
                new MaterialDef { id = Thep, displayName = "Thép", description = "Thép tôi nhiều lần, cứng và bén." },
                new MaterialDef { id = HuyenThiet, displayName = "Huyền thiết", description = "Kim loại đen hiếm, thường chỉ có ở mãnh thú." },
            };

            c.forgeLevels = new[]
            {
                new ForgeLevelDef { title = "Lò đất", upgradeCost = new Cost() },
                new ForgeLevelDef { title = "Lò gạch", upgradeCost = new Cost(120, M(Dong, 6), M(GoLim, 4)) },
                new ForgeLevelDef { title = "Lò bễ đôi", upgradeCost = new Cost(350, M(Sat, 10), M(GoLim, 6)) },
                new ForgeLevelDef { title = "Lò Huyền thiết", upgradeCost = new Cost(900, M(Thep, 10), M(HuyenThiet, 3)) },
            };

            c.tiers = new[]
            {
                new WeaponTierDef { id = "dong", displayName = "Đồng", requiredForgeLevel = 1, damageMultiplier = 1.10f,
                    forgeCost = new Cost(20, M(Dong, 4), M(Tre, 2)), refineMaterialId = Dong },
                new WeaponTierDef { id = "sat", displayName = "Sắt", requiredForgeLevel = 2, damageMultiplier = 1.25f,
                    forgeCost = new Cost(60, M(Sat, 5), M(GoLim, 2)), refineMaterialId = Sat },
                new WeaponTierDef { id = "thep", displayName = "Thép", requiredForgeLevel = 3, damageMultiplier = 1.45f,
                    forgeCost = new Cost(150, M(Thep, 5), M(Sat, 3), M(GoLim, 2)), refineMaterialId = Thep },
                new WeaponTierDef { id = "huyen_thiet", displayName = "Huyền thiết", requiredForgeLevel = 4, damageMultiplier = 1.75f,
                    forgeCost = new Cost(400, M(HuyenThiet, 3), M(Thep, 4), M(GoLim, 3)), refineMaterialId = HuyenThiet },
            };

            System.Func<int, WeaponConfig> W = i => weapons != null && i < weapons.Length ? weapons[i] : null;
            c.blueprints = new[]
            {
                new BlueprintDef { id = "kiem", displayName = "Kiếm", baseWeapon = W(0), costMultiplier = 1f, knownFromStart = true },
                new BlueprintDef { id = "dao", displayName = "Đao", baseWeapon = W(1), costMultiplier = 1.1f },
                new BlueprintDef { id = "thuong", displayName = "Thương", baseWeapon = W(2), costMultiplier = 1.2f },
                new BlueprintDef { id = "con", displayName = "Côn", baseWeapon = W(3), costMultiplier = 0.8f, knownFromStart = true },
                new BlueprintDef { id = "song_dao", displayName = "Song đao", baseWeapon = W(4), costMultiplier = 1.5f },
                new BlueprintDef { id = "quat_sat", displayName = "Quạt sắt", baseWeapon = W(5), costMultiplier = 1.3f },
            };
            c.armorySize = 6;
            c.loadoutSlots = 2;

            c.refineDamagePerLevel = 0.06f;
            c.refineCapPerForgeLevel = 2;
            c.refineSilverBase = 30;
            c.refineMaterialBase = 2;

            c.maxLevel = 30;
            c.xpBase = 100;
            c.xpGrowth = 1.3f;
            c.talentChoices = 3;
            c.talents = new[]
            {
                new TalentDef { id = "khi_huyet", displayName = "Khí huyết +12", stat = StatKind.MaxHealth, amount = 12f },
                new TalentDef { id = "the_luc", displayName = "Thể lực +12", stat = StatKind.MaxStamina, amount = 12f },
                new TalentDef { id = "ho_the", displayName = "Hộ thể +10 giáp", stat = StatKind.StartArmor, amount = 10f },
                new TalentDef { id = "luc_tay", displayName = "Lực tay +5% sát thương", stat = StatKind.DamagePercent, amount = 5f },
                new TalentDef { id = "dai_luc", displayName = "Đại lực +8% sát thương", stat = StatKind.DamagePercent, amount = 8f },
                new TalentDef { id = "thiet_bo_sam", displayName = "Thiết bố sam +20 khí huyết", stat = StatKind.MaxHealth, amount = 20f },
            };

            c.startingKit = new Cost(30, M(Dong, 4), M(Tre, 2));
            c.abandonCountsAsDeath = true;

            c.silverPerBotKill = 25;
            c.xpPerBotKill = 60;
            c.extractSilver = 40;
            c.clearBonusSilver = 100;
            c.botLoot = new LootTable
            {
                rolls = 2, silverMin = 10, silverMax = 30, scrollChance = 0.05f,
                entries = new[]
                {
                    new LootEntry { materialId = Tre, min = 1, max = 3, weight = 25f },
                    new LootEntry { materialId = GoLim, min = 1, max = 2, weight = 20f },
                    new LootEntry { materialId = Dong, min = 1, max = 3, weight = 25f },
                    new LootEntry { materialId = Sat, min = 1, max = 2, weight = 18f },
                    new LootEntry { materialId = Thep, min = 1, max = 1, weight = 10f },
                    new LootEntry { materialId = HuyenThiet, min = 1, max = 1, weight = 2f },
                },
            };
            c.cacheLoot = new LootTable
            {
                rolls = 2, silverMin = 5, silverMax = 20, scrollChance = 0f,
                entries = new[]
                {
                    new LootEntry { materialId = Tre, min = 1, max = 3, weight = 35f },
                    new LootEntry { materialId = GoLim, min = 1, max = 2, weight = 30f },
                    new LootEntry { materialId = Dong, min = 1, max = 2, weight = 25f },
                    new LootEntry { materialId = Sat, min = 1, max = 1, weight = 10f },
                },
            };

            c.extractionOpensAfter = 90f;
            c.extractionHoldSeconds = 5f;
            c.extractionRadius = 3f;
        }
    }
}
