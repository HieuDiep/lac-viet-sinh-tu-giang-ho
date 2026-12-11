using System.Collections.Generic;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Survival
{
    /// <summary>
    /// Loot lying in the world (dropped by a beast or rival, or a supply jar). Collected automatically when the player
    /// walks over it (no extra button on mobile). Kept in a static list: no scene searches.
    /// </summary>
    public sealed class LootPickup : MonoBehaviour
    {
        private static readonly List<LootPickup> s_Active = new List<LootPickup>(64);
        public static IReadOnlyList<LootPickup> Active => s_Active;

        [SerializeField] private Transform visual;
        [Tooltip("Seconds after spawning before it can be collected (lets the death pose play).")]
        [SerializeField] private float collectDelay = 0.4f;
        [Tooltip("Removed after this many seconds (0 = never). Supply jars never expire.")]
        [SerializeField] private float lifetime = 120f;

        private float _age;

        public LootBundle Bundle { get; private set; } = new LootBundle();
        public bool CanCollect => _age >= collectDelay && Bundle != null && !Bundle.IsEmpty;

        public void Setup(LootBundle bundle, Transform visualRoot, float delay, float lifeSeconds)
        {
            Bundle = bundle ?? new LootBundle();
            visual = visualRoot;
            collectDelay = delay;
            lifetime = lifeSeconds;
        }

        /// <summary>For pickups placed in the editor (supply jars): the contents are rolled when the match starts.</summary>
        public void SetBundle(LootBundle bundle) => Bundle = bundle ?? new LootBundle();

        private void OnEnable()
        {
            if (!s_Active.Contains(this)) s_Active.Add(this);
        }

        private void OnDisable() => s_Active.Remove(this);

        private void Update()
        {
            float dt = Time.deltaTime;
            _age += dt;
            if (visual != null) visual.Rotate(0f, 60f * dt, 0f, Space.World);
            if (lifetime > 0f && _age > lifetime) Destroy(gameObject);
        }

        /// <summary>Empties the pickup and removes it from the world.</summary>
        public LootBundle Collect()
        {
            LootBundle b = Bundle;
            Bundle = new LootBundle();
            gameObject.SetActive(false);
            Destroy(gameObject);
            return b;
        }

        /// <summary>Nearest collectable pickup within <paramref name="radius"/>, or null.</summary>
        public static LootPickup FindNearest(Vector3 position, float radius)
        {
            LootPickup best = null;
            float bestSqr = radius * radius;
            for (int i = 0; i < s_Active.Count; i++)
            {
                LootPickup p = s_Active[i];
                if (p == null || !p.CanCollect) continue;
                float sqr = (p.transform.position - position).sqrMagnitude;
                if (sqr > bestSqr) continue;
                best = p;
                bestSqr = sqr;
            }
            return best;
        }

        /// <summary>
        /// Spawns a loot bundle. Uses <paramref name="prefab"/> when given, else a PLACEHOLDER pouch
        /// (ASSET_REGISTER U-021) tinted by <paramref name="color"/>.
        /// </summary>
        public static LootPickup Spawn(LootBundle bundle, Vector3 position, GameObject prefab, Material material, Color color)
        {
            var go = new GameObject("Loot");
            go.transform.position = position;
            Transform vis;
            if (prefab != null)
            {
                vis = Instantiate(prefab, go.transform).transform;
                vis.localPosition = Vector3.zero;
            }
            else
            {
                GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cube.GetComponent<Collider>());
                cube.name = "PH_LootPouch";
                vis = cube.transform;
                vis.SetParent(go.transform, false);
                vis.localPosition = new Vector3(0f, 0.35f, 0f);
                vis.localScale = new Vector3(0.35f, 0.35f, 0.35f);
                var r = cube.GetComponent<Renderer>();
                if (material != null) r.sharedMaterial = material;
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_BaseColor", color);
                mpb.SetColor("_Color", color);
                r.SetPropertyBlock(mpb);
            }
            var p = go.AddComponent<LootPickup>();
            p.Setup(bundle, vis, 0.4f, 120f);
            return p;
        }
    }
}
