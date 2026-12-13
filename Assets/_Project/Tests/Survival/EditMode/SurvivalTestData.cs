using LacViet.Beasts;
using LacViet.Combat;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Tests
{
    public static class SurvivalTestData
    {
        public const float Dt = 1f / 30f;

        public static WeaponConfig Weapon(string id, float damage = 10f)
        {
            var w = ScriptableObject.CreateInstance<WeaponConfig>();
            w.weaponId = id;
            w.combo = new[] { new AttackData { damage = damage, range = 2f, active = 0.1f, arcDegrees = 90f } };
            w.heavy = new AttackData { damage = damage * 2f, range = 2f, active = 0.1f, arcDegrees = 90f };
            return w;
        }

        /// <summary>The shipped default balance (same numbers the builder writes into the asset).</summary>
        public static ProgressionConfig Progression()
        {
            var c = ScriptableObject.CreateInstance<ProgressionConfig>();
            ProgressionPresets.ApplyDefaults(c, new[] { Weapon("kiem"), Weapon("dao"), Weapon("thuong"), Weapon("con"), Weapon("song_dao"), Weapon("quat_sat") });
            return c;
        }

        public static ProgressionService Service(out MemoryProfileStore store, ProgressionConfig config = null)
        {
            store = new MemoryProfileStore();
            return new ProgressionService(config ?? Progression(), store);
        }

        /// <summary>Gives the current life plenty of everything.</summary>
        public static void MakeRich(ProgressionService s, int amount = 10000)
        {
            s.Life.silver = amount;
            s.Life.materials.Clear();
            foreach (var m in s.Config.materials)
                s.Life.materials.Add(new MaterialStack { materialId = m.id, amount = amount });
        }

        public static BeastConfig Beast(BeastTemperament temperament, bool boss = false)
        {
            var b = ScriptableObject.CreateInstance<BeastConfig>();
            b.temperament = temperament;
            b.isBoss = boss;
            b.aggroRange = 10f;
            b.loseRange = 20f;
            b.territoryRadius = 8f;
            b.leashRange = 25f;
            b.roamPauseMax = 1f;
            b.maxIdleSeconds = 3f;
            b.stuckTime = 1f;
            b.attackRangeFactor = 1f;
            b.attackIntervalMin = 0.5f;
            b.attackIntervalMax = 0.5f;
            b.heavyChance = 0f;
            b.fleeHealthFraction = 0.2f;
            b.fleeDuration = 3f;
            b.provokedMemory = 5f;
            return b;
        }
    }
}
