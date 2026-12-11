namespace LacViet.Combat
{
    /// <summary>
    /// Starting numbers for the six weapon families + bare hands (GAME_DESIGN §4). Used once to create the
    /// WeaponConfig assets; afterwards designers tune the assets, never this file.
    /// </summary>
    public static class WeaponPresets
    {
        private static AttackData A(string name, float dmg, float windup, float active, float recovery,
            float range, float arc, float cost, float stun)
        {
            return new AttackData
            {
                name = name, damage = dmg, windup = windup, active = active, recovery = recovery,
                range = range, arcDegrees = arc, staminaCost = cost, hitStun = stun,
            };
        }

        private static void Set(WeaponConfig w, string id, string display, WeaponType type, AttackData heavy, params AttackData[] combo)
        {
            w.weaponId = id;
            w.displayName = display;
            w.type = type;
            w.combo = combo;
            w.heavy = heavy;
        }

        public static void Unarmed(WeaponConfig w) => Set(w, "tay_khong", "Tay không", WeaponType.Unarmed,
            A("Song chưởng", 16f, 0.50f, 0.15f, 0.50f, 1.6f, 90f, 15f, 0.5f),
            A("Quyền 1", 6f, 0.20f, 0.10f, 0.25f, 1.4f, 90f, 5f, 0.25f),
            A("Quyền 2", 7f, 0.20f, 0.10f, 0.25f, 1.4f, 90f, 5f, 0.25f),
            A("Cước 3", 10f, 0.30f, 0.12f, 0.40f, 1.6f, 100f, 8f, 0.4f));

        public static void Sword(WeaponConfig w) => Set(w, "kiem", "Kiếm", WeaponType.Sword,
            A("Trọng kích", 32f, 0.65f, 0.18f, 0.60f, 2.6f, 120f, 22f, 0.7f),
            A("Chém 1", 12f, 0.30f, 0.12f, 0.30f, 2.2f, 100f, 8f, 0.3f),
            A("Chém 2", 14f, 0.25f, 0.12f, 0.30f, 2.2f, 110f, 8f, 0.3f),
            A("Đâm 3", 20f, 0.35f, 0.15f, 0.50f, 2.6f, 50f, 12f, 0.5f));

        public static void Saber(WeaponConfig w) => Set(w, "dao", "Đao", WeaponType.Saber,
            A("Bổ đao", 40f, 0.75f, 0.18f, 0.70f, 2.5f, 130f, 26f, 0.9f),
            A("Chém ngang", 16f, 0.35f, 0.14f, 0.35f, 2.3f, 120f, 11f, 0.35f),
            A("Chém xéo", 18f, 0.30f, 0.14f, 0.35f, 2.3f, 120f, 11f, 0.35f),
            A("Bổ dọc", 26f, 0.45f, 0.16f, 0.55f, 2.4f, 70f, 15f, 0.6f));

        public static void Spear(WeaponConfig w) => Set(w, "thuong", "Thương", WeaponType.Spear,
            A("Phi thương", 34f, 0.70f, 0.16f, 0.65f, 3.6f, 30f, 24f, 0.8f),
            A("Đâm 1", 11f, 0.30f, 0.12f, 0.30f, 3.2f, 40f, 8f, 0.3f),
            A("Đâm 2", 11f, 0.25f, 0.12f, 0.30f, 3.2f, 40f, 8f, 0.3f),
            A("Quét", 13f, 0.35f, 0.14f, 0.40f, 2.8f, 150f, 10f, 0.35f),
            A("Đâm xuyên", 22f, 0.40f, 0.14f, 0.55f, 3.4f, 35f, 12f, 0.55f));

        public static void Staff(WeaponConfig w) => Set(w, "con", "Côn", WeaponType.Staff,
            A("Phong ba côn", 28f, 0.65f, 0.22f, 0.60f, 2.8f, 200f, 22f, 0.8f),
            A("Quét 1", 9f, 0.25f, 0.14f, 0.28f, 2.7f, 160f, 7f, 0.3f),
            A("Quét 2", 9f, 0.25f, 0.14f, 0.28f, 2.7f, 160f, 7f, 0.3f),
            A("Chọc", 11f, 0.25f, 0.12f, 0.30f, 2.9f, 50f, 7f, 0.35f),
            A("Bổ côn", 18f, 0.40f, 0.16f, 0.50f, 2.7f, 90f, 11f, 0.6f));

        public static void DualBlades(WeaponConfig w) => Set(w, "song_dao", "Song đao", WeaponType.DualBlades,
            A("Lốc xoáy", 26f, 0.55f, 0.30f, 0.60f, 1.9f, 360f, 22f, 0.6f),
            A("Liên trảm 1", 7f, 0.15f, 0.10f, 0.20f, 1.8f, 110f, 5f, 0.2f),
            A("Liên trảm 2", 7f, 0.15f, 0.10f, 0.20f, 1.8f, 110f, 5f, 0.2f),
            A("Liên trảm 3", 8f, 0.15f, 0.10f, 0.20f, 1.8f, 110f, 5f, 0.2f),
            A("Liên trảm 4", 8f, 0.15f, 0.10f, 0.22f, 1.8f, 110f, 5f, 0.25f),
            A("Song sát", 14f, 0.25f, 0.12f, 0.45f, 1.9f, 120f, 9f, 0.45f));

        public static void IronFan(WeaponConfig w) => Set(w, "quat_sat", "Quạt sắt", WeaponType.IronFan,
            A("Phong quạt", 24f, 0.60f, 0.20f, 0.55f, 2.2f, 140f, 20f, 1.0f),
            A("Phẩy 1", 8f, 0.22f, 0.12f, 0.26f, 2.0f, 130f, 6f, 0.4f),
            A("Phẩy 2", 9f, 0.22f, 0.12f, 0.26f, 2.0f, 130f, 6f, 0.4f),
            A("Gạt", 10f, 0.25f, 0.12f, 0.30f, 2.0f, 130f, 7f, 0.45f),
            A("Khép quạt", 16f, 0.35f, 0.14f, 0.45f, 2.1f, 60f, 10f, 0.6f));
    }
}
