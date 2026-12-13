using LacViet.Combat;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Beasts
{
    /// <summary>Starting numbers for the six beasts (hươu sao has no model yet, so the arena uses rắn instead; T-085). Applied once when the builder creates the assets; tuned in the assets after.</summary>
    public static class BeastPresets
    {
        public static readonly string[] Ids = { "ho", "trau_rung", "khi", "huou_sao", "ran", "thuong_luong" };

        private static AttackData A(string n, float dmg, float windup, float active, float recovery, float range, float arc, float stun)
            => new AttackData { name = n, damage = dmg, windup = windup, active = active, recovery = recovery, range = range, arcDegrees = arc, staminaCost = 0f, hitStun = stun };

        private static LootEntry E(string id, int min, int max, float w) => new LootEntry { materialId = id, min = min, max = max, weight = w };

        /// <summary>Fills a beast and its attack/combat/movement assets for <paramref name="id"/>.</summary>
        public static void Apply(string id, BeastConfig b, WeaponConfig attack, CombatConfig combat, LacViet.Player.MovementConfig move)
        {
            b.beastId = id;
            attack.type = WeaponType.Unarmed;
            attack.weaponId = "beast_" + id;
            combat.maxArmor = 0f; combat.startArmor = 0f;
            combat.maxStamina = 500f; combat.staminaRegenPerSecond = 200f;
            switch (id)
            {
                case "ho": // Hổ: hunts on sight, hard hitting, worth the risk
                    b.displayName = "Hổ"; b.temperament = BeastTemperament.Aggressive;
                    b.aggroRange = 12f; b.loseRange = 22f; b.territoryRadius = 9f; b.leashRange = 26f;
                    b.attackIntervalMin = 1.0f; b.attackIntervalMax = 2.0f; b.heavyChance = 0.25f; b.fleeHealthFraction = 0.15f;
                    b.xpReward = 45; b.respawnSeconds = 60f;
                    b.loot = new LootTable { rolls = 2, silverMin = 5, silverMax = 15, scrollChance = 0.06f,
                        entries = new[] { E(ProgressionPresets.Sat, 1, 2, 40f), E(ProgressionPresets.Thep, 1, 2, 25f), E(ProgressionPresets.Dong, 1, 3, 30f), E(ProgressionPresets.HuyenThiet, 1, 1, 5f) } };
                    b.bodyColor = new Color(0.9f, 0.55f, 0.15f); b.bodySize = new Vector3(1.9f, 1.0f, 0.65f);
                    combat.maxHealth = 120f;
                    attack.displayName = "Vuốt hổ";
                    attack.combo = new[] { A("Vồ", 14f, 0.45f, 0.15f, 0.5f, 2.0f, 90f, 0.35f), A("Cào", 12f, 0.3f, 0.12f, 0.6f, 2.0f, 110f, 0.3f) };
                    attack.heavy = A("Lao vồ", 26f, 0.7f, 0.2f, 0.9f, 2.6f, 70f, 0.7f);
                    move.walkSpeed = 3.0f; move.sprintSpeed = 6.0f; move.height = 1.1f; move.radius = 0.5f;
                    break;
                case "trau_rung": // Trâu rừng: peaceful until you get close or hit it, then charges with horns
                    b.displayName = "Trâu rừng"; b.temperament = BeastTemperament.Territorial;
                    b.aggroRange = 10f; b.loseRange = 18f; b.territoryRadius = 10f; b.leashRange = 22f;
                    b.attackIntervalMin = 1.4f; b.attackIntervalMax = 2.4f; b.heavyChance = 0.4f; b.fleeHealthFraction = 0f;
                    b.xpReward = 35; b.respawnSeconds = 50f; b.roamMoveScale = 0.35f;
                    b.loot = new LootTable { rolls = 2, silverMin = 0, silverMax = 10, scrollChance = 0.02f,
                        entries = new[] { E(ProgressionPresets.GoLim, 1, 3, 40f), E(ProgressionPresets.Tre, 2, 4, 35f), E(ProgressionPresets.Sat, 1, 1, 25f) } };
                    b.bodyColor = new Color(0.28f, 0.25f, 0.24f); b.bodySize = new Vector3(2.2f, 1.3f, 0.9f);
                    combat.maxHealth = 180f;
                    attack.displayName = "Sừng trâu";
                    attack.combo = new[] { A("Húc", 16f, 0.5f, 0.15f, 0.7f, 2.2f, 80f, 0.5f) };
                    attack.heavy = A("Húc lao", 30f, 0.9f, 0.25f, 1.0f, 3.0f, 60f, 0.9f);
                    move.walkSpeed = 2.2f; move.sprintSpeed = 5.0f; move.height = 1.4f; move.radius = 0.6f;
                    break;
                case "khi": // Khỉ: weak, fast, annoying; cheap XP and bamboo
                    b.displayName = "Khỉ"; b.temperament = BeastTemperament.Aggressive;
                    b.aggroRange = 9f; b.loseRange = 16f; b.territoryRadius = 7f; b.leashRange = 18f;
                    b.attackIntervalMin = 0.6f; b.attackIntervalMax = 1.2f; b.heavyChance = 0.05f; b.fleeHealthFraction = 0.35f;
                    b.xpReward = 15; b.respawnSeconds = 30f; b.roamMoveScale = 0.7f;
                    b.loot = new LootTable { rolls = 1, silverMin = 2, silverMax = 8, scrollChance = 0f,
                        entries = new[] { E(ProgressionPresets.Tre, 1, 2, 60f), E(ProgressionPresets.Dong, 1, 1, 40f) } };
                    b.bodyColor = new Color(0.45f, 0.32f, 0.2f); b.bodySize = new Vector3(0.8f, 0.6f, 0.4f);
                    combat.maxHealth = 40f;
                    attack.displayName = "Cắn";
                    attack.combo = new[] { A("Cắn", 6f, 0.25f, 0.1f, 0.35f, 1.4f, 100f, 0.2f) };
                    attack.heavy = A("Cào xé", 10f, 0.4f, 0.12f, 0.5f, 1.5f, 120f, 0.3f);
                    move.walkSpeed = 3.5f; move.sprintSpeed = 6.8f; move.height = 0.7f; move.radius = 0.3f;
                    break;
                case "huou_sao": // Hươu sao: runs away, must be cornered; good XP for little danger
                    b.displayName = "Hươu sao"; b.temperament = BeastTemperament.Timid;
                    b.aggroRange = 8f; b.loseRange = 14f; b.territoryRadius = 9f; b.leashRange = 20f;
                    b.attackIntervalMin = 1.2f; b.attackIntervalMax = 2.0f; b.heavyChance = 0f; b.fleeHealthFraction = 1f; b.fleeDuration = 3f;
                    b.xpReward = 20; b.respawnSeconds = 35f; b.roamMoveScale = 0.4f;
                    b.loot = new LootTable { rolls = 1, silverMin = 5, silverMax = 15, scrollChance = 0f,
                        entries = new[] { E(ProgressionPresets.Tre, 1, 2, 50f), E(ProgressionPresets.GoLim, 1, 1, 50f) } };
                    b.bodyColor = new Color(0.75f, 0.5f, 0.3f); b.bodySize = new Vector3(1.5f, 1.1f, 0.45f);
                    combat.maxHealth = 50f;
                    attack.displayName = "Đá hậu";
                    attack.combo = new[] { A("Đá", 8f, 0.35f, 0.12f, 0.5f, 1.6f, 90f, 0.3f) };
                    attack.heavy = A("Đá hậu", 12f, 0.5f, 0.12f, 0.6f, 1.6f, 90f, 0.5f);
                    move.walkSpeed = 3.0f; move.sprintSpeed = 7.0f; move.height = 1.2f; move.radius = 0.4f;
                    break;
                case "ran": // Rắn hổ mang: small, quick strikes, low health; easy XP if you see it first
                    b.displayName = "Rắn hổ mang"; b.temperament = BeastTemperament.Aggressive;
                    b.aggroRange = 7f; b.loseRange = 13f; b.territoryRadius = 6f; b.leashRange = 15f;
                    b.attackIntervalMin = 0.8f; b.attackIntervalMax = 1.6f; b.heavyChance = 0.2f; b.fleeHealthFraction = 0.25f;
                    b.xpReward = 20; b.respawnSeconds = 35f; b.roamMoveScale = 0.5f;
                    b.loot = new LootTable { rolls = 1, silverMin = 4, silverMax = 12, scrollChance = 0.02f,
                        entries = new[] { E(ProgressionPresets.Dong, 1, 2, 50f), E(ProgressionPresets.Tre, 1, 2, 30f), E(ProgressionPresets.Sat, 1, 1, 20f) } };
                    b.shape = BeastShape.Serpent;
                    b.bodyColor = new Color(0.2f, 0.22f, 0.12f); b.bodySize = new Vector3(2.4f, 0.3f, 0.2f);
                    combat.maxHealth = 35f;
                    attack.displayName = "Nanh rắn";
                    attack.combo = new[] { A("Mổ", 8f, 0.3f, 0.1f, 0.45f, 1.5f, 60f, 0.25f) };
                    attack.heavy = A("Phun nọc", 14f, 0.55f, 0.12f, 0.6f, 2.2f, 40f, 0.5f);
                    move.walkSpeed = 2.0f; move.sprintSpeed = 4.5f; move.height = 0.5f; move.radius = 0.22f; move.stepOffset = 0.2f;
                    break;
                case "thuong_luong": // Thuồng luồng: legendary river serpent boss guarding its den; drops Huyền thiết and scrolls
                    b.displayName = "Thuồng luồng"; b.temperament = BeastTemperament.Territorial; b.isBoss = true;
                    b.aggroRange = 14f; b.loseRange = 24f; b.territoryRadius = 8f; b.leashRange = 20f;
                    b.attackIntervalMin = 1.2f; b.attackIntervalMax = 2.2f; b.heavyChance = 0.35f; b.fleeHealthFraction = 0f;
                    b.xpReward = 200; b.respawnSeconds = 240f; b.roamMoveScale = 0.3f;
                    b.loot = new LootTable { rolls = 4, silverMin = 60, silverMax = 120, scrollChance = 0.6f,
                        entries = new[] { E(ProgressionPresets.HuyenThiet, 1, 2, 35f), E(ProgressionPresets.Thep, 2, 3, 40f), E(ProgressionPresets.Sat, 2, 4, 25f) } };
                    b.shape = BeastShape.Serpent;
                    b.bodyColor = new Color(0.15f, 0.45f, 0.4f); b.bodySize = new Vector3(5.0f, 1.3f, 1.0f);
                    combat.maxHealth = 500f; combat.maxArmor = 100f; combat.startArmor = 100f; combat.armorAbsorbFraction = 0.3f;
                    attack.displayName = "Nanh thuồng luồng";
                    attack.combo = new[] { A("Đớp", 18f, 0.55f, 0.18f, 0.6f, 3.0f, 70f, 0.5f), A("Quật đuôi", 22f, 0.6f, 0.2f, 0.8f, 3.4f, 200f, 0.6f) };
                    attack.heavy = A("Cuộn siết", 38f, 1.0f, 0.3f, 1.1f, 3.6f, 140f, 1.0f);
                    move.walkSpeed = 2.0f; move.sprintSpeed = 4.5f; move.height = 1.4f; move.radius = 0.65f; // capsule needs height >= 2 * radius
                    break;
            }
            move.jumpHeight = 0.5f;
            move.canDodgeInAir = false;
            b.combat = combat;
            b.attack = attack;
            b.movement = move;
        }
    }
}
