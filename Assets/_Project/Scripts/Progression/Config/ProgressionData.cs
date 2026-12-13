using System;

namespace LacViet.Progression
{
    /// <summary>An amount of one forging material (nguyên liệu).</summary>
    [Serializable]
    public struct MaterialAmount
    {
        public string materialId;
        public int amount;

        public MaterialAmount(string id, int count)
        {
            materialId = id;
            amount = count;
        }
    }

    /// <summary>Silver (bạc) plus materials. Used for forge upgrades, forging, starting kits.</summary>
    [Serializable]
    public sealed class Cost
    {
        public int silver;
        public MaterialAmount[] materials = new MaterialAmount[0];

        public Cost() { }

        public Cost(int silverAmount, params MaterialAmount[] mats)
        {
            silver = silverAmount;
            materials = mats ?? new MaterialAmount[0];
        }
    }

    /// <summary>A forging material: Tre, Gỗ lim, Đồng, Sắt, Thép, Huyền thiết.</summary>
    [Serializable]
    public sealed class MaterialDef
    {
        public string id;
        public string displayName;
        public string description;
    }

    /// <summary>One level of the village forge (lò rèn). <see cref="upgradeCost"/> is the price of reaching this level.</summary>
    [Serializable]
    public sealed class ForgeLevelDef
    {
        public string title;
        public Cost upgradeCost = new Cost();
    }

    /// <summary>Weapon tier by metal. Higher tiers need a better forge.</summary>
    [Serializable]
    public sealed class WeaponTierDef
    {
        public string id;
        public string displayName;
        public int requiredForgeLevel = 1;
        public float damageMultiplier = 1f;
        public Cost forgeCost = new Cost();
        public string refineMaterialId;
    }

    /// <summary>A weapon that can be forged. Knowledge of blueprints (bí kíp rèn) is the only thing that survives death.</summary>
    [Serializable]
    public sealed class BlueprintDef
    {
        public string id;
        public string displayName;
        /// <summary>Base WeaponConfig asset (combo, reach, timings). Kept as object so pure logic needs no Unity asset.</summary>
        public LacViet.Combat.WeaponConfig baseWeapon;
        public float costMultiplier = 1f;
        public bool knownFromStart;
    }

    public enum StatKind
    {
        MaxHealth = 0,     // Khí huyết
        MaxStamina = 1,    // Thể lực
        StartArmor = 2,    // Hộ thể
        DamagePercent = 3, // Lực tay (% sát thương)
    }

    /// <summary>A choice offered on level up (tu luyện).</summary>
    [Serializable]
    public sealed class TalentDef
    {
        public string id;
        public string displayName;
        public StatKind stat;
        public float amount;
    }

    [Serializable]
    public sealed class LootEntry
    {
        public string materialId;
        public int min = 1;
        public int max = 1;
        public float weight = 1f;
    }

    /// <summary>Weighted drop table: <see cref="rolls"/> picks from <see cref="entries"/> plus silver and a chance of a blueprint scroll.</summary>
    [Serializable]
    public sealed class LootTable
    {
        public int rolls = 1;
        public int silverMin;
        public int silverMax;
        public LootEntry[] entries = new LootEntry[0];
        public float scrollChance;
    }
}
