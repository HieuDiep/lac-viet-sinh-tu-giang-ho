using LacViet.Combat;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Survival
{
    /// <summary>
    /// Drops loot where its Fighter falls: the beast's own table (<see cref="ILootSource"/>), else the rival table from
    /// <see cref="ProgressionConfig.botLoot"/>. Drops every death, so respawning beasts can be farmed.
    /// </summary>
    [RequireComponent(typeof(Fighter))]
    public sealed class LootDropper : MonoBehaviour
    {
        private static System.Random s_rng = new System.Random(4242);

        [SerializeField] private ProgressionConfig config;
        [SerializeField] private Material pouchMaterial;
        [SerializeField] private Color pouchColor = new Color(0.8f, 0.6f, 0.2f);

        private Fighter _fighter;
        private ILootSource _source;

        public LootPickup LastDrop { get; private set; }

        public void Setup(ProgressionConfig progression, Material material, Color color)
        {
            config = progression;
            pouchMaterial = material;
            pouchColor = color;
        }

        /// <summary>Tests: deterministic drops.</summary>
        public static void SeedForTests(int seed) => s_rng = new System.Random(seed);

        private void Awake()
        {
            _fighter = GetComponent<Fighter>();
            _source = GetComponent<ILootSource>();
        }

        private void OnEnable()
        {
            if (_fighter == null) _fighter = GetComponent<Fighter>();
            _fighter.Died += OnDied;
        }

        private void OnDisable()
        {
            if (_fighter != null) _fighter.Died -= OnDied;
        }

        private void OnDied()
        {
            LootTable table = _source != null ? _source.Loot : (config != null ? config.botLoot : null);
            if (table == null) return;
            LootBundle bundle = LootRoller.Roll(table, s_rng);
            if (bundle.IsEmpty) return;
            LastDrop = LootPickup.Spawn(bundle, transform.position + transform.forward * 0.6f, null, pouchMaterial, pouchColor);
        }
    }
}
