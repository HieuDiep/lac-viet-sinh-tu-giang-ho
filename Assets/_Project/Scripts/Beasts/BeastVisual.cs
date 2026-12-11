using LacViet.Combat;
using UnityEngine;

namespace LacViet.Beasts
{
    /// <summary>
    /// PLACEHOLDER beast body (ASSET_REGISTER U-020): a low-poly figure assembled from primitives with procedural gait,
    /// hit flash and death pose, until rigged CC0 animal models are swapped in (T-085). Game logic never depends on it.
    /// </summary>
    public sealed class BeastVisual : MonoBehaviour
    {
        [SerializeField] private Fighter fighter;
        [SerializeField] private Transform root;
        [SerializeField] private Transform[] legs = new Transform[0];
        [SerializeField] private Transform[] segments = new Transform[0];
        [SerializeField] private Renderer[] renderers = new Renderer[0];
        [SerializeField] private Color bodyColor = Color.white;
        [SerializeField] private float strideSpeed = 9f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _mpb;
        private Vector3 _lastPos;
        private float _phase;
        private float _flash;
        private float _deathBlend;

        /// <summary>Creates the placeholder body under this object (editor builder and tests).</summary>
        public void Build(BeastConfig config, Fighter owner, Material material)
        {
            fighter = owner;
            bodyColor = config.bodyColor;
            var r = new GameObject("PH_BeastBody").transform;
            r.SetParent(transform, false);
            root = r;
            Vector3 s = config.bodySize;
            var rs = new System.Collections.Generic.List<Renderer>();

            if (config.shape == BeastShape.Serpent)
            {
                const int count = 7;
                segments = new Transform[count];
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)(count - 1);
                    float d = Mathf.Lerp(s.y, s.y * 0.45f, t);
                    var seg = Part(PrimitiveType.Sphere, r, new Vector3(0f, d * 0.5f, s.x * 0.5f - t * s.x), new Vector3(d, d, d * 1.3f), material, rs);
                    seg.name = "Segment" + i;
                    segments[i] = seg;
                }
                Part(PrimitiveType.Cube, segments[0], new Vector3(0f, 0.25f, 0.45f), new Vector3(0.7f, 0.3f, 0.6f), material, rs).name = "Jaw";
                legs = new Transform[0];
            }
            else
            {
                float legH = s.y * 0.55f;
                Part(PrimitiveType.Capsule, r, new Vector3(0f, legH + s.y * 0.25f, 0f), new Vector3(s.z, s.x * 0.5f, s.y * 0.6f), material, rs, Quaternion.Euler(90f, 0f, 0f)).name = "Body";
                Part(PrimitiveType.Cube, r, new Vector3(0f, legH + s.y * 0.45f, s.x * 0.5f), new Vector3(s.z * 0.8f, s.y * 0.45f, s.y * 0.5f), material, rs).name = "Head";
                Part(PrimitiveType.Cube, r, new Vector3(0f, legH + s.y * 0.35f, -s.x * 0.55f), new Vector3(0.08f, 0.08f, s.x * 0.35f), material, rs, Quaternion.Euler(-25f, 0f, 0f)).name = "Tail";
                legs = new Transform[4];
                for (int i = 0; i < 4; i++)
                {
                    float x = (i % 2 == 0 ? -1f : 1f) * s.z * 0.35f;
                    float z = (i < 2 ? 1f : -1f) * s.x * 0.3f;
                    var pivot = new GameObject("LegPivot" + i).transform;
                    pivot.SetParent(r, false);
                    pivot.localPosition = new Vector3(x, legH, z);
                    Part(PrimitiveType.Cube, pivot, new Vector3(0f, -legH * 0.5f, 0f), new Vector3(s.z * 0.22f, legH, s.z * 0.22f), material, rs);
                    legs[i] = pivot;
                }
                segments = new Transform[0];
            }
            renderers = rs.ToArray();
            ApplyColor(0f);
        }

        private static Transform Part(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat,
            System.Collections.Generic.List<Renderer> rs, Quaternion? rot = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Collider c = go.GetComponent<Collider>();
            if (c != null)
            {
                if (Application.isPlaying) Destroy(c);
                else DestroyImmediate(c);
            }
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = rot ?? Quaternion.identity;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (mat != null) renderer.sharedMaterial = mat;
            rs.Add(renderer);
            return go.transform;
        }

        private void OnEnable()
        {
            _lastPos = transform.position;
            if (fighter == null) fighter = GetComponent<Fighter>();
            if (fighter != null) fighter.DamageTaken += OnDamaged;
        }

        private void OnDisable()
        {
            if (fighter != null) fighter.DamageTaken -= OnDamaged;
        }

        private void OnDamaged(DamageOutcome o)
        {
            if (o.Damage > 0f) _flash = 0.15f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || root == null) return;
            Vector3 d = transform.position - _lastPos;
            d.y = 0f;
            _lastPos = transform.position;
            float speed = d.magnitude / dt;
            _phase += speed * strideSpeed * dt / Mathf.Max(0.5f, transform.lossyScale.x);

            float swing = Mathf.Clamp01(speed / 3f) * 35f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float sign = (i == 0 || i == 3) ? 1f : -1f;
                legs[i].localRotation = Quaternion.Euler(Mathf.Sin(_phase) * swing * sign, 0f, 0f);
            }
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == null) continue;
                Vector3 lp = segments[i].localPosition;
                lp.x = Mathf.Sin(_phase * 0.6f - i * 0.8f) * 0.25f * (0.3f + Mathf.Clamp01(speed / 3f));
                segments[i].localPosition = lp;
            }

            bool dead = fighter != null && fighter.Health != null && !fighter.IsAlive;
            _deathBlend = Mathf.MoveTowards(_deathBlend, dead ? 1f : 0f, dt * 3f);
            root.localRotation = Quaternion.Euler(0f, 0f, 80f * _deathBlend);

            if (_flash > 0f) _flash -= dt;
            ApplyColor(_flash > 0f ? 0.7f : (dead ? -0.4f : 0f));
        }

        private void ApplyColor(float tint)
        {
            if (renderers == null) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            Color c = tint >= 0f ? Color.Lerp(bodyColor, Color.white, tint) : Color.Lerp(bodyColor, Color.gray, -tint);
            _mpb.SetColor(BaseColorId, c);
            _mpb.SetColor(ColorId, c);
            for (int i = 0; i < renderers.Length; i++) if (renderers[i] != null) renderers[i].SetPropertyBlock(_mpb);
        }
    }
}
