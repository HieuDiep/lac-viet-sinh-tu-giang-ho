using System.Collections.Generic;
using UnityEngine;

namespace LacViet.Combat
{
    /// <summary>Rules shared by every fighter: health, stamina, block/parry windows, targeting. All balance numbers here.</summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Combat Config", fileName = "CombatConfig")]
    public sealed class CombatConfig : ScriptableObject
    {
        [Header("Health & armour")]
        [Min(1f)] public float maxHealth = 100f;
        [Min(0f)] public float maxArmor = 50f;
        [Tooltip("Armour equipped at spawn (loot adds more in M4).")]
        [Min(0f)] public float startArmor = 0f;
        [Tooltip("Fraction of each hit absorbed by armour while armour lasts.")]
        [Range(0f, 1f)] public float armorAbsorbFraction = 0.5f;

        [Header("Stamina (thể lực)")]
        [Min(1f)] public float maxStamina = 100f;
        [Min(0f)] public float staminaRegenPerSecond = 25f;
        [Tooltip("Seconds after spending stamina before it regenerates.")]
        [Min(0f)] public float staminaRegenDelay = 0.8f;
        [Min(0f)] public float sprintStaminaPerSecond = 10f;
        [Min(0f)] public float dodgeStaminaCost = 15f;

        [Header("Block (đỡ đòn)")]
        [Tooltip("Damage removed by blocking a light attack.")]
        [Range(0f, 1f)] public float blockDamageReduction = 0.8f;
        [Tooltip("Damage removed by blocking a heavy attack.")]
        [Range(0f, 1f)] public float heavyBlockDamageReduction = 0.4f;
        [Tooltip("Stamina spent per point of incoming damage while blocking.")]
        [Min(0f)] public float blockStaminaPerDamage = 1.2f;
        [Tooltip("Hits from inside this frontal arc can be blocked (degrees).")]
        [Range(10f, 360f)] public float blockArcDegrees = 140f;
        [Min(0f)] public float blockStunSeconds = 0.12f;
        [Tooltip("Movement multiplier while blocking.")]
        [Range(0f, 1f)] public float blockMoveMultiplier = 0.4f;
        [Tooltip("How fast the body turns toward the aim direction while blocking (deg/s).")]
        [Min(0f)] public float blockTurnSpeed = 540f;
        [Min(0f)] public float guardBreakStunSeconds = 1.0f;

        [Header("Parry (phản đòn)")]
        [Tooltip("A hit landing within this many seconds after raising the guard is parried.")]
        [Min(0f)] public float parryWindow = 0.18f;
        [Tooltip("After raising the guard, a new parry window is only granted after this many seconds (anti-spam).")]
        [Min(0f)] public float parryCooldown = 0.6f;
        [Tooltip("Stun applied to the attacker whose hit was parried.")]
        [Min(0f)] public float parryStunSeconds = 1.2f;
        public bool heavyCanBeParried = true;

        [Header("Attack input")]
        [Tooltip("Seconds an early attack press is remembered (combo input buffer).")]
        [Min(0f)] public float inputBufferTime = 0.2f;
        [Tooltip("After the last swing ends, a press within this time continues the combo; later presses restart it.")]
        [Min(0f)] public float comboContinueWindow = 0.35f;
        [Tooltip("Hold the attack button this long for a heavy attack.")]
        [Min(0.05f)] public float heavyHoldTime = 0.35f;

        [Header("Targeting & hit detection")]
        [Tooltip("Height of the attack origin above the character's feet (m).")]
        [Min(0f)] public float attackHeight = 1.1f;
        [Tooltip("Targets whose centre is more than this above/below the attack origin are not hit (m).")]
        [Min(0.1f)] public float maxHeightDifference = 1.2f;
        [Tooltip("Largest hurtbox radius considered by the overlap query (m).")]
        [Min(0f)] public float maxTargetRadius = 0.6f;
        [Tooltip("When an attack starts, the fighter snaps to the nearest enemy within this range...")]
        [Min(0f)] public float softLockRange = 3.5f;
        [Tooltip("...and within this arc around the aim direction (degrees).")]
        [Range(0f, 360f)] public float softLockArcDegrees = 120f;
        [Tooltip("Layers containing fighter hurtboxes.")]
        public LayerMask hurtboxMask = ~0;
        [Tooltip("Layers that block attacks (walls). Fighters on these layers are ignored automatically.")]
        public LayerMask obstacleMask = ~0;

        [Header("Weapons")]
        [Tooltip("Weapon slots besides bare hands (GAME_DESIGN §4: 2).")]
        [Range(1, 4)] public int weaponSlots = 2;
        [Tooltip("Max distance to pick a weapon up (m).")]
        [Min(0.1f)] public float pickupRadius = 2f;
        [Tooltip("Seconds a dropped weapon cannot be picked up again (stops instant re-pickup).")]
        [Min(0f)] public float droppedWeaponPickupDelay = 1f;

        public List<string> Validate()
        {
            var errors = new List<string>();
            if (maxHealth <= 0f) errors.Add("maxHealth must be > 0");
            if (startArmor > maxArmor) errors.Add("startArmor must be <= maxArmor");
            if (maxStamina <= 0f) errors.Add("maxStamina must be > 0");
            if (parryWindow > parryCooldown) errors.Add("parryWindow should be <= parryCooldown");
            if (heavyBlockDamageReduction > blockDamageReduction) errors.Add("heavy attacks should be harder to block than light ones");
            if (weaponSlots < 1) errors.Add("weaponSlots must be >= 1");
            return errors;
        }
    }
}
