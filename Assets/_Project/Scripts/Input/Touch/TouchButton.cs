using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace LacViet.Input.Touch
{
    /// <summary>
    /// On-screen button that reports press-this-frame and held state to the input source.
    /// Visuals (T-091): metal-rimmed frame, icon, press glow + scale punch, radial cool-down overlay and a dimmed
    /// "not available" state. Visual-only state never changes what <see cref="ConsumePress"/>/<see cref="Held"/> report.
    /// </summary>
    public sealed class TouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private Graphic background;
        [SerializeField] private Color normalColor = new Color(1f, 1f, 1f, 0.35f);
        [SerializeField] private Color pressedColor = new Color(1f, 0.85f, 0.4f, 0.75f);

        [Header("Styled visuals (optional)")]
        [SerializeField] private Image icon;
        [SerializeField] private Image glow;
        [SerializeField] private Image cooldown;
        [SerializeField] private float pressedScale = 0.88f;
        [SerializeField] private float scaleSharpness = 22f;

        private int _pointerId = int.MinValue;
        private bool _pendingPress;
        private bool _highlighted;
        private bool _available = true;
        private float _cooldown01;
        private float _scale = 1f;
        private float _flash;

        public bool Held => _pointerId != int.MinValue;
        public bool Highlighted => _highlighted;
        public bool Available => _available;
        public float Cooldown01 => _cooldown01;
        public Image Icon => icon;

        public void Setup(Graphic graphic)
        {
            background = graphic;
            Refresh();
        }

        /// <summary>Styled button: frame colours stay white-tinted (the sprite carries the look).</summary>
        public void SetupVisuals(Image frame, Image iconImage, Image glowImage, Image cooldownImage)
        {
            background = frame;
            icon = iconImage;
            glow = glowImage;
            cooldown = cooldownImage;
            normalColor = new Color(1f, 1f, 1f, 0.92f);
            pressedColor = new Color(1f, 0.9f, 0.7f, 1f);
            if (cooldown != null)
            {
                cooldown.type = Image.Type.Filled;
                cooldown.fillMethod = Image.FillMethod.Radial360;
                cooldown.fillOrigin = (int)Image.Origin360.Top;
                cooldown.fillClockwise = false;
                cooldown.fillAmount = 0f;
                cooldown.raycastTarget = false;
            }
            if (glow != null) glow.raycastTarget = false;
            if (icon != null) icon.raycastTarget = false;
            Refresh();
        }

        /// <summary>True once per physical press.</summary>
        public bool ConsumePress()
        {
            bool p = _pendingPress;
            _pendingPress = false;
            return p;
        }

        public void SetHighlighted(bool on)
        {
            if (_highlighted == on) return;
            _highlighted = on;
            Refresh();
        }

        /// <summary>Remaining cool-down as a fraction (1 = just used, 0 = ready). Visual only.</summary>
        public void SetCooldown(float remaining01)
        {
            remaining01 = Mathf.Clamp01(remaining01);
            if (Mathf.Approximately(remaining01, _cooldown01)) return;
            bool finished = _cooldown01 > 0f && remaining01 <= 0f;
            _cooldown01 = remaining01;
            if (cooldown != null) cooldown.fillAmount = remaining01;
            if (finished) _flash = 1f; // "ready" ping
            Refresh();
        }

        /// <summary>Dims the icon when the action cannot be used now (e.g. not enough stamina). Visual only.</summary>
        public void SetAvailable(bool available)
        {
            if (_available == available) return;
            _available = available;
            Refresh();
        }

        private void OnDisable()
        {
            _pointerId = int.MinValue;
            _pendingPress = false;
            _scale = 1f;
            transform.localScale = Vector3.one;
            Refresh();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Held) return;
            _pointerId = eventData.pointerId;
            _pendingPress = true;
            _flash = 1f;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId) return;
            _pointerId = int.MinValue;
            Refresh();
        }

        private void Update()
        {
            if (icon == null && glow == null) return; // legacy plain button: no animation
            float dt = Time.unscaledDeltaTime;
            float target = Held ? pressedScale : 1f;
            _scale = Mathf.Lerp(_scale, target, 1f - Mathf.Exp(-scaleSharpness * dt));
            transform.localScale = new Vector3(_scale, _scale, 1f);
            if (_flash > 0f)
            {
                _flash = Mathf.Max(0f, _flash - dt * 3.5f);
                UpdateGlow();
            }
        }

        private void Refresh()
        {
            bool lit = Held || _highlighted;
            if (background != null) background.color = lit ? pressedColor : normalColor;
            if (icon != null)
            {
                float a = _available && _cooldown01 <= 0f ? 1f : 0.45f;
                icon.color = lit ? new Color(1f, 0.93f, 0.72f, 1f) : new Color(1f, 1f, 1f, a);
            }
            UpdateGlow();
        }

        private void UpdateGlow()
        {
            if (glow == null) return;
            float a = Held ? 0.95f : _highlighted ? 0.6f : 0f;
            a = Mathf.Max(a, _flash * 0.8f);
            glow.color = new Color(1f, 0.86f, 0.55f, a);
            glow.enabled = a > 0.01f;
        }
    }
}
