using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.Network
{
    /// <summary>
    /// Multiplayer menu and in-match HUD, built at runtime (uGUI) so the scene builder stays small.
    /// Every button does something real (CLAUDE.md: no fake buttons): internet buttons are hidden when the project is not
    /// linked to Unity Cloud, LAN buttons are hidden on Web (browsers cannot open UDP sockets).
    /// </summary>
    public sealed class MultiplayerUI : MonoBehaviour
    {
        [SerializeField] private MultiplayerBootstrap bootstrap;
        [SerializeField] private LocalInputRig rig;
        [Tooltip("Font with Vietnamese glyphs (Inter, ASSET_REGISTER A-006).")]
        [SerializeField] private Font font;

        private static readonly Color PanelColor = new Color(0.08f, 0.06f, 0.05f, 0.86f);
        private static readonly Color ButtonColor = new Color(0.55f, 0.18f, 0.12f, 0.95f);
        private static readonly Color Gold = new Color(0.96f, 0.82f, 0.45f);

        private GameObject _menu, _hud, _deathOverlay;
        private Text _status, _hudInfo, _hudScore, _weaponLabel;
        private InputField _codeField, _ipField;
        private Image _hpFill, _staminaFill;
        private float _nextHudText;
        private readonly StringBuilder _sb = new StringBuilder(256);

        public void Setup(MultiplayerBootstrap mp, LocalInputRig localRig, Font uiFont)
        {
            bootstrap = mp;
            rig = localRig;
            font = uiFont;
        }

        private void Start()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (Application.isBatchMode) return; // headless server / test client: no UI
            BuildCanvas();
            bootstrap.StateChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (bootstrap != null) bootstrap.StateChanged -= Refresh;
        }

        private void Update()
        {
            if (_menu == null) return;
            bool inGame = bootstrap.InGame;
            if (_menu.activeSelf == inGame) Refresh();
            if (inGame) UpdateHud();
        }

        private void Refresh()
        {
            if (_menu == null) return;
            bool inGame = bootstrap.InGame;
            _menu.SetActive(!inGame);
            _hud.SetActive(inGame);
            if (rig != null) rig.Suspended = !inGame;
            _status.text = bootstrap.Status;
        }

        private void UpdateHud()
        {
            NetworkPlayer me = NetworkPlayer.Local;
            if (me != null)
            {
                _hpFill.fillAmount = me.MaxHealth > 0f ? Mathf.Clamp01(me.Health / me.MaxHealth) : 0f;
                _staminaFill.fillAmount = me.StaminaFraction;
                _deathOverlay.SetActive(!me.IsAliveNet);
            }
            else
            {
                _deathOverlay.SetActive(false);
            }

            if (Time.unscaledTime < _nextHudText) return;
            _nextHudText = Time.unscaledTime + 0.25f;

            _weaponLabel.text = me != null && me.Weapon != null ? me.Weapon.displayName + "  (Tab / Đổi)" : "";

            _sb.Clear();
            string code = bootstrap.RoomCode;
            if (!string.IsNullOrEmpty(code)) _sb.Append("Mã phòng: ").Append(code).Append('\n');
            _sb.Append("Người chơi: ").Append(NetworkPlayer.All.Count).Append('/').Append(bootstrap.Config != null ? bootstrap.Config.maxPlayers : 4);
            if (!bootstrap.IsHostOrServer) _sb.Append("   Ping: ").Append(bootstrap.RttMs).Append(" ms");
            else _sb.Append("   (Bạn là chủ phòng)");
            _hudInfo.text = _sb.ToString();

            _sb.Clear();
            for (int i = 0; i < NetworkPlayer.All.Count; i++)
            {
                NetworkPlayer p = NetworkPlayer.All[i];
                if (p == null) continue;
                _sb.Append(p == me ? "▶ " : "   ").Append(p.DisplayName)
                   .Append("  hạ ").Append(p.Kills.ToString(CultureInfo.InvariantCulture))
                   .Append(" / bị hạ ").Append(p.Deaths.ToString(CultureInfo.InvariantCulture)).Append('\n');
            }
            _hudScore.text = _sb.ToString();
        }

        // ------------------------------------------------------------------ construction

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("MultiplayerCanvas", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // above the touch controls
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = (RectTransform)canvasGo.transform;

            BuildMenu(root);
            BuildHud(root);
        }

        private void BuildMenu(RectTransform root)
        {
            // Full-screen blocker so clicks in the menu never lock the cursor or reach the game.
            _menu = Panel(root, "Menu", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(0f, 0f, 0f, 0.55f));
            RectTransform box = Panel((RectTransform)_menu.transform, "Box", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(900f, 760f), PanelColor).GetComponent<RectTransform>();

            Label(box, "Title", "LẠC VIỆT — Chơi cùng bạn bè", 54, Gold, new Vector2(0f, 320f), new Vector2(860f, 80f));
            _status = Label(box, "Status", "", 30, Color.white, new Vector2(0f, 250f), new Vector2(860f, 60f));

            float y = 160f;
            if (bootstrap.OnlineAvailable)
            {
                Label(box, "OnlineHeader", "Qua internet (tối đa " + (bootstrap.Config != null ? bootstrap.Config.maxPlayers : 4) + " người)", 30, Gold, new Vector2(0f, y), new Vector2(860f, 50f));
                y -= 75f;
                Button(box, "QuickPlay", "Tìm trận nhanh", new Vector2(-215f, y), new Vector2(400f, 90f), () => _ = bootstrap.QuickPlayAsync());
                Button(box, "CreateRoom", "Tạo phòng riêng", new Vector2(215f, y), new Vector2(400f, 90f), () => _ = bootstrap.CreateRoomAsync());
                y -= 105f;
                _codeField = Field(box, "Code", "Mã phòng", new Vector2(-215f, y), new Vector2(400f, 80f));
                _codeField.characterValidation = InputField.CharacterValidation.Alphanumeric;
                Button(box, "JoinRoom", "Vào phòng", new Vector2(215f, y), new Vector2(400f, 80f), () => _ = bootstrap.JoinRoomAsync(_codeField.text));
                y -= 110f;
            }
            else
            {
                Label(box, "OnlineOff", "Chơi qua internet: chưa bật trong bản này", 28, new Color(1f, 0.7f, 0.6f), new Vector2(0f, y), new Vector2(860f, 50f));
                y -= 90f;
            }

            if (bootstrap.DirectAvailable)
            {
                Label(box, "LanHeader", "Mạng LAN / máy chủ riêng", 30, Gold, new Vector2(0f, y), new Vector2(860f, 50f));
                y -= 75f;
                Button(box, "LanHost", "Tạo phòng LAN", new Vector2(-215f, y), new Vector2(400f, 80f), () => bootstrap.StartDirect(true, true, null));
                _ipField = Field(box, "Ip", "Địa chỉ IP", new Vector2(215f, y), new Vector2(400f, 80f));
                _ipField.text = "127.0.0.1";
                y -= 95f;
                Button(box, "LanJoin", "Vào phòng LAN", new Vector2(215f, y), new Vector2(400f, 80f), () => bootstrap.StartDirect(false, false, _ipField.text));
            }
        }

        private void BuildHud(RectTransform root)
        {
            _hud = new GameObject("Hud", typeof(RectTransform));
            var hud = (RectTransform)_hud.transform;
            hud.SetParent(root, false);
            hud.anchorMin = Vector2.zero;
            hud.anchorMax = Vector2.one;
            hud.offsetMin = hud.offsetMax = Vector2.zero;

            // Bars, top-left.
            _hpFill = Bar(hud, "Health", "Máu", new Vector2(40f, -40f), new Color(0.78f, 0.15f, 0.12f));
            _staminaFill = Bar(hud, "Stamina", "Thể lực", new Vector2(40f, -95f), new Color(0.85f, 0.7f, 0.25f));
            _weaponLabel = Label(hud, "Weapon", "", 26, Gold, Vector2.zero, new Vector2(600f, 40f));
            Anchor(_weaponLabel.rectTransform, new Vector2(0f, 1f), new Vector2(40f, -150f), TextAnchor.UpperLeft);

            // Room info + scoreboard, top-right.
            _hudInfo = Label(hud, "Info", "", 26, Color.white, Vector2.zero, new Vector2(620f, 80f));
            Anchor(_hudInfo.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -30f), TextAnchor.UpperRight);
            _hudScore = Label(hud, "Score", "", 24, new Color(1f, 1f, 1f, 0.9f), Vector2.zero, new Vector2(620f, 200f));
            Anchor(_hudScore.rectTransform, new Vector2(1f, 1f), new Vector2(-40f, -120f), TextAnchor.UpperRight);

            GameObject leave = Button(hud, "Leave", "Rời trận", Vector2.zero, new Vector2(220f, 70f), () => _ = bootstrap.LeaveAsync());
            var lrt = (RectTransform)leave.transform;
            lrt.anchorMin = lrt.anchorMax = lrt.pivot = new Vector2(1f, 1f);
            lrt.anchoredPosition = new Vector2(-40f, -330f);

            _deathOverlay = Panel(hud, "Defeated", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(760f, 120f), PanelColor);
            Label((RectTransform)_deathOverlay.transform, "Text", "Bạn đã bị hạ — đang chờ hồi sinh…", 40, Gold, Vector2.zero, new Vector2(740f, 100f));
            _deathOverlay.GetComponent<Image>().raycastTarget = false;
            _deathOverlay.SetActive(false);
        }

        // ------------------------------------------------------------------ widgets

        private static void Anchor(RectTransform rt, Vector2 corner, Vector2 offset, TextAnchor align)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = corner;
            rt.anchoredPosition = offset;
            var t = rt.GetComponent<Text>();
            if (t != null) t.alignment = align;
        }

        private GameObject Panel(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            if (anchorMin == anchorMax)
            {
                rt.anchoredPosition = pos;
                rt.sizeDelta = size;
            }
            else
            {
                rt.offsetMin = rt.offsetMax = Vector2.zero;
            }
            go.AddComponent<Image>().color = color;
            return go;
        }

        private Text Label(RectTransform parent, string name, string text, int size, Color color, Vector2 pos, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = box;
            var t = go.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private GameObject Button(RectTransform parent, string name, string text, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = ButtonColor;
            var b = go.AddComponent<UnityEngine.UI.Button>();
            b.targetGraphic = img;
            b.onClick.AddListener(onClick);
            Text label = Label(rt, "Label", text, 32, Color.white, Vector2.zero, size);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            return go;
        }

        private InputField Field(RectTransform parent, string name, string placeholder, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            var img = go.AddComponent<Image>();
            img.color = new Color(1f, 0.97f, 0.9f, 1f);
            Text ph = Label(rt, "Placeholder", placeholder, 30, new Color(0.3f, 0.3f, 0.3f, 0.8f), Vector2.zero, size - new Vector2(30f, 10f));
            Text tx = Label(rt, "Text", "", 32, new Color(0.1f, 0.08f, 0.06f), Vector2.zero, size - new Vector2(30f, 10f));
            tx.supportRichText = false;
            var field = go.AddComponent<InputField>();
            field.targetGraphic = img;
            field.textComponent = tx;
            field.placeholder = ph;
            field.characterLimit = 32;
            return field;
        }

        private Image Bar(RectTransform parent, string name, string caption, Vector2 offset, Color fill)
        {
            GameObject back = Panel(parent, name, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, 40f), new Color(0f, 0f, 0f, 0.6f));
            var brt = (RectTransform)back.transform;
            brt.pivot = new Vector2(0f, 1f);
            brt.anchoredPosition = offset;
            back.GetComponent<Image>().raycastTarget = false;

            var fillGo = new GameObject("Fill", typeof(RectTransform));
            var frt = (RectTransform)fillGo.transform;
            frt.SetParent(brt, false);
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(3f, 3f);
            frt.offsetMax = new Vector2(-3f, -3f);
            var img = fillGo.AddComponent<Image>();
            img.color = fill;
            img.raycastTarget = false;
            // Filled images need a sprite; a 1x1 white texture keeps this independent of built-in UI sprites.
            img.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f));
            img.type = Image.Type.Filled;
            img.fillMethod = Image.FillMethod.Horizontal;
            img.fillAmount = 1f;

            Text t = Label(brt, "Caption", caption, 24, Color.white, Vector2.zero, new Vector2(400f, 40f));
            t.rectTransform.anchorMin = Vector2.zero;
            t.rectTransform.anchorMax = Vector2.one;
            t.rectTransform.offsetMin = new Vector2(12f, 0f);
            t.rectTransform.offsetMax = Vector2.zero;
            t.alignment = TextAnchor.MiddleLeft;
            return img;
        }
    }
}
