using LacViet.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.Presentation
{
    /// <summary>
    /// Player vitals (T-093), top-left: health with a trailing "chip" bar and numbers, stamina, inner power (khinh công).
    /// Also a red damage vignette that flashes on hits and pulses at low health. Built from code when bound; reads the
    /// player's <see cref="Fighter"/> and <see cref="QingGongController"/> (no gameplay is changed here).
    /// Text is refreshed only when the rounded value changes, so there are no per-frame string allocations.
    /// </summary>
    public sealed class PlayerHud : MonoBehaviour
    {
        [SerializeField] private Font font;
        [SerializeField] private float chipDelay = 0.45f;
        [SerializeField] private float chipSpeed = 0.6f;
        [SerializeField] private float barSharpness = 14f;
        [SerializeField, Range(0f, 1f)] private float lowHealthFraction = 0.3f;

        private Fighter _fighter;
        private QingGongController _qingGong;
        private Image _hpFill, _hpChip, _staminaFill, _qiFill, _vignette;
        private GameObject _qiRow;
        private Text _hpText;
        private int _shownHp = -1, _shownMax = -1;
        private float _hpShown = 1f, _chip = 1f, _chipWait, _flash;

        public RectTransform Root { get; private set; }
        public float HealthShown => _hpShown;
        public float ChipShown => _chip;
        public float VignetteAlpha => _vignette != null ? _vignette.color.a : 0f;
        public string HealthText => _hpText != null ? _hpText.text : null;

        public void Bind(Fighter fighter, QingGongController qingGong, Font uiFont)
        {
            if (_fighter != null) _fighter.DamageTaken -= OnDamage;
            _fighter = fighter;
            _qingGong = qingGong;
            if (uiFont != null) font = uiFont;
            if (Root == null) Build();
            if (_fighter != null) _fighter.DamageTaken += OnDamage;
            _qiRow.SetActive(_qingGong != null);
            _hpShown = _chip = Health01();
            Refresh(0f);
        }

        private void OnDestroy()
        {
            if (_fighter != null) _fighter.DamageTaken -= OnDamage;
        }

        private void Build()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            HudKit.EnsureEventSystem();
            RectTransform safe = HudKit.CreateCanvas(transform, "PlayerHudCanvas", 15);

            // Damage vignette first so it draws under the panels.
            _vignette = HudKit.Sliced(safe, "DamageVignette", "vignette_damage", new Color(1f, 1f, 1f, 0f), Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(0.7f, 0f, 0f, 0f));
            _vignette.type = Image.Type.Simple;
            _vignette.color = new Color(1f, 1f, 1f, 0f);

            Image panel = HudKit.Sliced(safe, "Vitals", "panel_dark", Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(24f, -178f), new Vector2(584f, -24f), new Color(0f, 0f, 0f, 0.5f));
            Root = panel.rectTransform;
            Transform p = panel.transform;

            HudKit.Icon(p, "HpIcon", "ic_heart", new Vector2(0f, 1f), new Vector2(44f, -40f), 44f, new Color(0.95f, 0.38f, 0.32f));
            _hpFill = HudKit.Bar(p, "HpBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(74f, -62f), new Vector2(-18f, -18f), HudKit.HealthColor, out _hpChip);
            _hpText = HudKit.Label(_hpFill.transform.parent, "HpText", "", font, 24, HudKit.TextLight, TextAnchor.MiddleRight,
                Vector2.zero, Vector2.one, new Vector2(12f, 0f), new Vector2(-14f, 0f));

            HudKit.Icon(p, "StaminaIcon", "ic_stamina", new Vector2(0f, 1f), new Vector2(44f, -86f), 34f, new Color(0.6f, 0.9f, 0.62f));
            _staminaFill = HudKit.Bar(p, "StaminaBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(74f, -100f), new Vector2(-18f, -72f), HudKit.StaminaColor, out Image sChip);
            sChip.enabled = false;

            Image qiBar = null;
            HudKit.Icon(p, "QiIcon", "ic_qi", new Vector2(0f, 1f), new Vector2(44f, -126f), 34f, new Color(0.62f, 0.76f, 1f));
            _qiFill = HudKit.Bar(p, "QiBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(74f, -140f), new Vector2(-18f, -112f), HudKit.QiColor, out qiBar);
            qiBar.enabled = false;
            _qiRow = _qiFill.transform.parent.gameObject;
            // the qi icon belongs to the row too
            p.Find("QiIcon").SetParent(_qiRow.transform, true);
        }

        private float Health01() => _fighter != null && _fighter.Health != null ? Mathf.Clamp01(_fighter.Health.Fraction) : 1f;

        private void OnDamage(DamageOutcome outcome)
        {
            if (outcome.Damage <= 0f) return;
            float max = _fighter != null && _fighter.Health != null ? Mathf.Max(1f, _fighter.Health.Max) : 100f;
            _flash = Mathf.Clamp(0.35f + outcome.Damage / max * 2.5f, 0.35f, 0.9f);
            _chipWait = chipDelay;
        }

        private void Update() => Refresh(Time.unscaledDeltaTime);

        private void Refresh(float dt)
        {
            if (Root == null) return;
            float hp = Health01();
            float k = dt > 0f ? 1f - Mathf.Exp(-barSharpness * dt) : 1f;
            _hpShown = Mathf.Lerp(_hpShown, hp, k);
            if (hp >= _chip) { _chip = hp; _chipWait = 0f; }
            else if (_chipWait > 0f) _chipWait -= dt;
            else _chip = Mathf.Max(hp, _chip - chipSpeed * dt);
            _hpFill.fillAmount = _hpShown;
            _hpChip.fillAmount = _chip;

            if (_fighter != null && _fighter.Health != null)
            {
                int cur = Mathf.CeilToInt(_fighter.Health.Current);
                int max = Mathf.RoundToInt(_fighter.Health.Max);
                if (cur != _shownHp || max != _shownMax)
                {
                    _shownHp = cur;
                    _shownMax = max;
                    _hpText.text = cur + " / " + max;
                }
            }

            if (_fighter != null && _fighter.Stamina != null)
                _staminaFill.fillAmount = Mathf.Lerp(_staminaFill.fillAmount, _fighter.Stamina.Fraction, k);
            if (_qingGong != null && _qingGong.InnerPower != null)
                _qiFill.fillAmount = Mathf.Lerp(_qiFill.fillAmount, _qingGong.InnerPower.Fraction, k);

            // Vignette: hit flash decays; below the low-health line it breathes.
            _flash = Mathf.Max(0f, _flash - dt * 1.6f);
            float low = 0f;
            bool alive = _fighter == null || _fighter.IsAlive;
            if (alive && hp < lowHealthFraction)
                low = (1f - hp / lowHealthFraction) * (0.25f + 0.2f * Mathf.Sin(Time.unscaledTime * 5f));
            _vignette.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Max(_flash, low)));
        }
    }
}
