using LacViet.Input.Touch;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.Presentation
{
    /// <summary>
    /// Gear button (top-right, left of the minimap) that opens the graphics panel (T-094): Thấp / Trung bình / Cao,
    /// FPS readout on/off. Every control is a real <see cref="Button"/> wired to <see cref="GraphicsQuality"/>.
    /// The match keeps running while it is open (one-life mode: no pausing to escape a fight).
    /// </summary>
    public sealed class SettingsMenu : MonoBehaviour
    {
        [SerializeField] private Font font;

        private GraphicsQuality _quality;
        private GameObject _panel;
        private Button _gear;
        private readonly Button[] _tierButtons = new Button[3];
        private Button _fpsButton;
        private Text _fpsText;

        public Button Gear => _gear;
        public bool IsOpen => _panel != null && _panel.activeSelf;
        public Button TierButton(GraphicsTier t) => _tierButtons[(int)t];
        public Button FpsButton => _fpsButton;
        public Text FpsText => _fpsText;

        public void Bind(GraphicsQuality quality, Font uiFont)
        {
            _quality = quality;
            if (uiFont != null) font = uiFont;
            if (_panel == null) Build();
            if (_quality != null) _quality.Changed += _ => RefreshButtons();
            RefreshButtons();
        }

        private void Build()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            HudKit.EnsureEventSystem();
            RectTransform safe = HudKit.CreateCanvas(transform, "SettingsCanvas", 30);

            // Gear: 96 px (touch-sized), right of centre, leaving the top-right corner to the minimap.
            Image gearImg = HudKit.Sliced(safe, "SettingsButton", "btn_frame", Color.white, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-404f, -124f), new Vector2(-308f, -28f), new Color(0f, 0f, 0f, 0.5f));
            gearImg.type = Image.Type.Simple;
            gearImg.raycastTarget = true;
            _gear = gearImg.gameObject.AddComponent<Button>();
            _gear.targetGraphic = gearImg;
            _gear.onClick.AddListener(Toggle);
            HudKit.Icon(gearImg.transform, "Icon", "ic_settings", new Vector2(0.5f, 0.5f), Vector2.zero, 56f, Color.white);

            _fpsText = HudKit.Label(safe, "Fps", "", font, 22, Color.white, TextAnchor.UpperRight, new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(-760f, -164f), new Vector2(-308f, -130f));
            gameObject.AddComponent<FpsCounter>().Setup(_fpsText);

            // Panel (centre), dimmed backdrop closes it.
            Image dim = HudKit.Sliced(safe, "SettingsBackdrop", "", new Color(0f, 0f, 0f, 0.45f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(0f, 0f, 0f, 0.45f));
            dim.raycastTarget = true;
            dim.gameObject.AddComponent<Button>().onClick.AddListener(Close);
            _panel = dim.gameObject;

            Image card = HudKit.Sliced(dim.transform, "Card", "panel_dark", Color.white, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(-460f, -250f), new Vector2(460f, 250f), new Color(0.1f, 0.08f, 0.07f, 0.95f));
            card.raycastTarget = true; // taps on the card do not close it
            HudKit.Label(card.transform, "Title", "ĐỒ HỌA", font, 44, HudKit.Gold, TextAnchor.UpperCenter, new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -86f), new Vector2(0f, -26f));

            for (int i = 0; i < 3; i++)
            {
                var tier = (GraphicsTier)i;
                float x0 = -400f + i * 270f;
                _tierButtons[i] = HudKit.Button(card.transform, "Tier_" + tier, GraphicsQuality.Label(tier), font, 34, false,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x0, 0f), new Vector2(x0 + 250f, 100f), () => _quality?.SetTier(tier));
            }
            HudKit.Label(card.transform, "Hint", "Thấp: nhẹ máy, 30 FPS · Trung bình: cân bằng · Cao: đẹp nhất", font, 24,
                new Color(0.85f, 0.8f, 0.7f), TextAnchor.MiddleCenter, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(20f, -60f), new Vector2(-20f, -10f));

            _fpsButton = HudKit.Button(card.transform, "FpsToggle", "", font, 30, false, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(-400f, 40f), new Vector2(60f, 136f), ToggleFps);
            HudKit.Button(card.transform, "Close", "Đóng", font, 32, true, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(130f, 40f), new Vector2(400f, 136f), Close);
            _panel.SetActive(false);
        }

        public void Toggle()
        {
            if (_panel == null) return;
            _panel.SetActive(!_panel.activeSelf);
            RefreshButtons();
        }

        public void Close()
        {
            if (_panel != null) _panel.SetActive(false);
        }

        private void ToggleFps()
        {
            FpsCounter.Enabled = !FpsCounter.Enabled;
            RefreshButtons();
        }

        private void RefreshButtons()
        {
            GraphicsTier current = _quality != null ? _quality.Tier : GraphicsTier.Medium;
            for (int i = 0; i < 3; i++)
            {
                if (_tierButtons[i] == null) continue;
                var img = (Image)_tierButtons[i].targetGraphic;
                bool on = (int)current == i;
                Sprite s = UiSprites.Get(on ? "button_lacquer" : "button_dark");
                if (s != null) img.sprite = s;
                else img.color = on ? HudKit.Lacquer : new Color(0.1f, 0.08f, 0.07f, 0.9f);
            }
            if (_fpsButton != null)
                _fpsButton.GetComponentInChildren<Text>().text = FpsCounter.Enabled ? "Hiện FPS: Bật" : "Hiện FPS: Tắt";
        }
    }
}
