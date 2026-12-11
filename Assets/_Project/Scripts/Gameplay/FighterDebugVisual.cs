using LacViet.Combat;
using LacViet.Core;
using UnityEngine;

namespace LacViet.Gameplay
{
    /// <summary>
    /// PLACEHOLDER feedback until combat animations exist (T-009/T-025): tints the body by combat state so
    /// windup, hit frames, block, parry and stun are readable in play tests. Uses a MaterialPropertyBlock (no allocations).
    /// </summary>
    public sealed class FighterDebugVisual : MonoBehaviour
    {
        [SerializeField] private Fighter fighter;
        [SerializeField] private Renderer[] renderers;
        [SerializeField] private Color baseColor = new Color(0.15f, 0.35f, 0.7f);
        [SerializeField] private Color windupColor = new Color(1f, 0.85f, 0.2f);
        [SerializeField] private Color activeColor = new Color(1f, 0.2f, 0.1f);
        [SerializeField] private Color blockColor = new Color(0.4f, 0.9f, 1f);
        [SerializeField] private Color parryColor = Color.white;
        [SerializeField] private Color stunColor = new Color(0.6f, 0.2f, 0.8f);
        [SerializeField] private Color deadColor = new Color(0.15f, 0.15f, 0.15f);
        [SerializeField] private float flashSeconds = 0.15f;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private MaterialPropertyBlock _block;
        private float _flashLeft;
        private Color _flashColor;

        public void Setup(Fighter target, Renderer[] targets, Color bodyColor)
        {
            fighter = target;
            renderers = targets;
            baseColor = bodyColor;
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            if (fighter == null) fighter = GetComponentInParent<Fighter>();
        }

        private void OnEnable()
        {
            if (fighter != null) fighter.DamageTaken += OnDamageTaken;
        }

        private void OnDisable()
        {
            if (fighter != null) fighter.DamageTaken -= OnDamageTaken;
        }

        private void OnDamageTaken(DamageOutcome o)
        {
            if (o.Result == DamageResult.Parried) Flash(parryColor);
            else if (o.Result == DamageResult.Hit || o.Result == DamageResult.GuardBroken || o.Result == DamageResult.Killed) Flash(activeColor);
        }

        private void Flash(Color c)
        {
            _flashColor = c;
            _flashLeft = flashSeconds;
        }

        private void LateUpdate()
        {
            if (fighter == null || renderers == null || fighter.Health == null) return;

            Color c;
            if (!fighter.IsAlive) c = deadColor;
            else if (_flashLeft > 0f) { c = _flashColor; _flashLeft -= Time.deltaTime; }
            else if (fighter.IsStunned) c = stunColor;
            else if (fighter.IsBlocking) c = blockColor;
            else if (fighter.AttackPhase == AttackPhase.Windup) c = windupColor;
            else if (fighter.AttackPhase == AttackPhase.Active) c = activeColor;
            else c = baseColor;

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer r = renderers[i];
                if (r == null) continue;
                r.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, c);
                _block.SetColor(ColorId, c);
                r.SetPropertyBlock(_block);
            }
        }
    }
}
