using System.Collections.Generic;
using LacViet.Combat;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Beasts
{
    /// <summary>How a beast reacts to people.</summary>
    public enum BeastTemperament
    {
        /// <summary>Hunts anyone who comes within aggro range (hổ, khỉ).</summary>
        Aggressive = 0,
        /// <summary>Ignores people until hit or until they enter its territory (trâu rừng, thuồng luồng).</summary>
        Territorial = 1,
        /// <summary>Runs from people; fights only when cornered and hit (hươu sao).</summary>
        Timid = 2,
    }

    public enum BeastShape { Quadruped = 0, Serpent = 1 }

    /// <summary>
    /// One kind of wild beast (mãnh thú) for farming XP and forging materials. Behaviour and rewards are data;
    /// health/armour come from <see cref="combat"/>, the bite/claw/horn from <see cref="attack"/>, speed from <see cref="movement"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "LacViet/Config/Beast Config", fileName = "Beast")]
    public sealed class BeastConfig : ScriptableObject
    {
        public string beastId = "ho";
        public string displayName = "Hổ";
        public BeastTemperament temperament = BeastTemperament.Aggressive;
        [Tooltip("Boss: never flees, bigger rewards, shown with a name plate.")]
        public bool isBoss;

        [Header("Body & combat")]
        public CombatConfig combat;
        public WeaponConfig attack;
        public LacViet.Player.MovementConfig movement;

        [Header("Perception & territory")]
        [Min(1f)] public float aggroRange = 12f;
        [Min(1f)] public float loseRange = 20f;
        [Tooltip("Roams inside this radius around its den.")]
        [Min(1f)] public float territoryRadius = 10f;
        [Tooltip("Gives up the chase and walks home when farther than this from the den.")]
        [Min(1f)] public float leashRange = 28f;
        [Min(0.02f)] public float perceptionInterval = 0.25f;
        [Tooltip("Seconds a hit keeps a territorial/timid beast angry or afraid.")]
        [Min(0f)] public float provokedMemory = 8f;

        [Header("Roaming")]
        [Tooltip("Stick deflection while roaming (0..1 of walk speed).")]
        [Range(0.1f, 1f)] public float roamMoveScale = 0.5f;
        [Tooltip("Longest stop at a roam point (s). Must stay below maxIdleSeconds.")]
        [Min(0f)] public float roamPauseMax = 1.5f;
        [Tooltip("A beast never stands still longer than this (GAME_DESIGN §5 applies to beasts too).")]
        [Min(0.5f)] public float maxIdleSeconds = 3f;
        [Min(1f)] public float roamTimeout = 8f;
        [Min(0.1f)] public float stuckTime = 1f;

        [Header("Fighting")]
        [Tooltip("Attacks when the target is within this multiple of the attack's opening range.")]
        [Min(0.3f)] public float attackRangeFactor = 0.9f;
        [Min(0f)] public float attackIntervalMin = 0.8f;
        [Min(0f)] public float attackIntervalMax = 1.8f;
        [Range(0f, 1f)] public float heavyChance = 0.2f;
        [Tooltip("Non-boss beasts run away below this health fraction.")]
        [Range(0f, 1f)] public float fleeHealthFraction = 0.2f;
        [Min(0f)] public float fleeDuration = 4f;

        [Header("Rewards (only when the player lands the killing blow; materials drop for anyone)")]
        [Min(0)] public int xpReward = 30;
        public LootTable loot = new LootTable();
        [Tooltip("Seconds after death before the beast returns to its den.")]
        [Min(1f)] public float respawnSeconds = 45f;

        [Header("Look (PLACEHOLDER until animal models are imported, ASSET_REGISTER U-020)")]
        public BeastShape shape = BeastShape.Quadruped;
        public Color bodyColor = new Color(0.85f, 0.5f, 0.15f);
        public Color accentColor = new Color(0.15f, 0.12f, 0.1f);
        [Tooltip("Body length, height and width (m).")]
        public Vector3 bodySize = new Vector3(1.8f, 0.9f, 0.6f);

        public List<string> Validate()
        {
            var e = new List<string>();
            if (string.IsNullOrEmpty(beastId)) e.Add("beastId empty");
            if (combat == null) e.Add("combat config missing");
            if (attack == null) e.Add("attack weapon missing");
            if (movement == null) e.Add("movement config missing");
            if (loseRange < aggroRange) e.Add("loseRange must be >= aggroRange");
            if (leashRange <= territoryRadius) e.Add("leashRange must be > territoryRadius");
            if (roamPauseMax >= maxIdleSeconds) e.Add("roamPauseMax must be < maxIdleSeconds");
            if (stuckTime >= maxIdleSeconds) e.Add("stuckTime must be < maxIdleSeconds");
            if (attackIntervalMax < attackIntervalMin) e.Add("attackIntervalMax < attackIntervalMin");
            return e;
        }
    }
}
