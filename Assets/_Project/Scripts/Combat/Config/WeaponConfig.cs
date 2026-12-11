using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>Stats of one weapon: light combo chain and heavy attack. No numbers live in combat code.</summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Weapon Config", fileName = "Weapon")]
    public sealed class WeaponConfig : ScriptableObject
    {
        public string weaponId = "kiem";
        public string displayName = "Kiếm";
        public WeaponType type = WeaponType.Sword;

        [Tooltip("Light attacks chained by pressing in rhythm (3–5 steps).")]
        public AttackData[] combo =
        {
            new AttackData { name = "Chém 1", damage = 12f, windup = 0.30f, active = 0.12f, recovery = 0.30f, range = 2.2f, arcDegrees = 100f, staminaCost = 8f, hitStun = 0.30f },
            new AttackData { name = "Chém 2", damage = 14f, windup = 0.25f, active = 0.12f, recovery = 0.30f, range = 2.2f, arcDegrees = 110f, staminaCost = 8f, hitStun = 0.30f },
            new AttackData { name = "Đâm 3", damage = 20f, windup = 0.35f, active = 0.15f, recovery = 0.50f, range = 2.6f, arcDegrees = 50f, staminaCost = 12f, hitStun = 0.50f },
        };

        [Tooltip("Heavy (charged) attack: hold the attack button.")]
        public AttackData heavy = new AttackData { name = "Trọng kích", damage = 32f, windup = 0.65f, active = 0.18f, recovery = 0.60f, range = 2.6f, arcDegrees = 120f, staminaCost = 22f, hitStun = 0.7f };

        [Tooltip("Optional prefab for the weapon lying on the ground. A placeholder is generated when empty.")]
        public GameObject pickupPrefab;

        public int ComboLength => combo != null ? combo.Length : 0;

        /// <summary>Longest reach of any attack, used by bots and hit queries.</summary>
        public float MaxRange
        {
            get
            {
                float r = heavy != null ? heavy.range : 0f;
                if (combo != null)
                    for (int i = 0; i < combo.Length; i++)
                        if (combo[i] != null && combo[i].range > r) r = combo[i].range;
                return r;
            }
        }

        /// <summary>Reach of the first combo step: the distance bots try to keep.</summary>
        public float OpeningRange => combo != null && combo.Length > 0 && combo[0] != null ? combo[0].range : MaxRange;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (string.IsNullOrEmpty(weaponId)) errors.Add("weaponId is empty");
            if (combo == null || combo.Length == 0) errors.Add("combo needs at least one attack");
            else
            {
                if (combo.Length > 5) errors.Add("combo should have at most 5 steps (GAME_DESIGN §4)");
                for (int i = 0; i < combo.Length; i++) ValidateAttack(combo[i], $"combo[{i}]", errors);
            }
            if (heavy == null) errors.Add("heavy attack missing");
            else ValidateAttack(heavy, "heavy", errors);
            return errors;
        }

        private static void ValidateAttack(AttackData a, string label, List<string> errors)
        {
            if (a == null) { errors.Add(label + " is null"); return; }
            if (a.damage < 0f) errors.Add(label + ".damage must be >= 0");
            if (a.active <= 0f) errors.Add(label + ".active must be > 0");
            if (a.range <= 0f) errors.Add(label + ".range must be > 0");
            if (a.arcDegrees <= 0f || a.arcDegrees > 360f) errors.Add(label + ".arcDegrees must be in (0, 360]");
            if (a.staminaCost < 0f) errors.Add(label + ".staminaCost must be >= 0");
        }
    }
}
