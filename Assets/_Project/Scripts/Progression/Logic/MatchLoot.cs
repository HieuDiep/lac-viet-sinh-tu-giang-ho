using System;
using System.Collections.Generic;

namespace LacViet.Progression
{
    /// <summary>A pile of loot: what one drop, cache or beast gives.</summary>
    public sealed class LootBundle
    {
        public int Silver;
        public int Xp;
        public int Scrolls;
        public readonly List<MaterialAmount> Materials = new List<MaterialAmount>();

        public bool IsEmpty => Silver <= 0 && Xp <= 0 && Scrolls <= 0 && Materials.Count == 0;

        public void AddMaterial(string id, int amount)
        {
            if (amount <= 0 || string.IsNullOrEmpty(id)) return;
            for (int i = 0; i < Materials.Count; i++)
            {
                if (Materials[i].materialId != id) continue;
                Materials[i] = new MaterialAmount(id, Materials[i].amount + amount);
                return;
            }
            Materials.Add(new MaterialAmount(id, amount));
        }

        public void Add(LootBundle other)
        {
            if (other == null) return;
            Silver += other.Silver;
            Xp += other.Xp;
            Scrolls += other.Scrolls;
            for (int i = 0; i < other.Materials.Count; i++) AddMaterial(other.Materials[i].materialId, other.Materials[i].amount);
        }

        public int MaterialCount(string id)
        {
            for (int i = 0; i < Materials.Count; i++) if (Materials[i].materialId == id) return Materials[i].amount;
            return 0;
        }
    }

    /// <summary>Loot carried during one match. Banked only if the player escapes alive.</summary>
    public sealed class MatchLoot
    {
        public readonly LootBundle Carried = new LootBundle();
        public int BotKills;
        public int BeastKills;

        public event Action Changed;

        public void Add(LootBundle bundle)
        {
            if (bundle == null || bundle.IsEmpty) return;
            Carried.Add(bundle);
            Changed?.Invoke();
        }

        public void AddKill(bool beast)
        {
            if (beast) BeastKills++;
            else BotKills++;
            Changed?.Invoke();
        }
    }

    /// <summary>Rolls weighted drop tables. Pure C#, deterministic for a given System.Random.</summary>
    public static class LootRoller
    {
        public static LootBundle Roll(LootTable table, Random rng)
        {
            var b = new LootBundle();
            if (table == null) return b;
            b.Silver = table.silverMax > table.silverMin ? rng.Next(table.silverMin, table.silverMax + 1) : table.silverMin;
            if (b.Silver < 0) b.Silver = 0;

            float total = 0f;
            if (table.entries != null) foreach (var e in table.entries) if (e != null && e.weight > 0f) total += e.weight;
            if (total > 0f)
            {
                for (int r = 0; r < table.rolls; r++)
                {
                    float pick = (float)rng.NextDouble() * total;
                    foreach (var e in table.entries)
                    {
                        if (e == null || e.weight <= 0f) continue;
                        pick -= e.weight;
                        if (pick > 0f) continue;
                        int n = e.max > e.min ? rng.Next(e.min, e.max + 1) : e.min;
                        b.AddMaterial(e.materialId, n);
                        break;
                    }
                }
            }
            if (table.scrollChance > 0f && rng.NextDouble() < table.scrollChance) b.Scrolls = 1;
            return b;
        }
    }
}
