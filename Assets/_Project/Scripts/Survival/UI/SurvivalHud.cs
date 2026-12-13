using System.Text;
using LacViet.Input.Touch;
using LacViet.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace LacViet.Survival.UI
{
    /// <summary>
    /// Match overlay for the one-life mode: life/level line, loot carried, escape boat status with hold bar, and the two
    /// result screens (Tử trận / Thoát hiểm) with a real button back to the forge. Built from code at bind time.
    /// Sits at the top of the screen so it never covers the touch controls (bottom corners).
    /// </summary>
    public sealed class SurvivalHud : MonoBehaviour
    {
        [SerializeField] private Font font;
        [Tooltip("Seconds between boat status text refreshes (keeps string allocations off most frames).")]
        [SerializeField] private float statusInterval = 0.2f;

        private MatchSession _session;
        private Text _lifeText;
        private Text _lootText;
        private Text _boatText;
        private Text _timerText;
        private Image _holdFill;
        private GameObject _holdBar;
        private GameObject _resultPanel;
        private Text _resultTitle;
        private Text _resultBody;
        private Button _resultButton;
        private float _statusTimer;

        public Button ResultButton => _resultButton;
        public string ResultTitle => _resultTitle != null ? _resultTitle.text : null;
        public bool ResultVisible => _resultPanel != null && _resultPanel.activeSelf;
        public string LootText => _lootText != null ? _lootText.text : null;

        public void SetFont(Font f) => font = f;

        public void Bind(MatchSession session)
        {
            _session = session;
            if (_lifeText == null) Build();
            session.Loot.Changed += RefreshLoot;
            RefreshLoot();
            RefreshLife();
        }

        private void OnDestroy()
        {
            if (_session != null && _session.Loot != null) _session.Loot.Changed -= RefreshLoot;
        }

        private void Build()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UiKit.EnsureEventSystem();
            RectTransform safe = UiKit.CreateCanvas(transform, "SurvivalHudCanvas", 20, out _);

            // T-093: the player vitals panel owns the top-left corner; life/loot sit just below it.
            Image left = UiKit.Decorate(UiKit.Panel(safe, "LifePanel", new Color(0.08f, 0.06f, 0.05f, 0.72f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -330f), new Vector2(584f, -190f)));
            _lifeText = UiKit.Label(left.transform, "Life", "", font, 26, UiKit.Gold, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(18f, 8f), new Vector2(-16f, -10f));
            _lootText = UiKit.Label(left.transform, "Loot", "", font, 22, UiKit.TextLight, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(18f, 10f), new Vector2(-16f, -48f));

            // Countdown ornament at the top centre: big mm:ss, status line under it.
            Image top = UiKit.Panel(safe, "BoatPanel", new Color(0.08f, 0.06f, 0.05f, 0.72f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-300f, -156f), new Vector2(300f, -20f));
            Sprite frame = UiSprites.Get("timer_frame");
            if (frame != null) { top.sprite = frame; top.type = Image.Type.Sliced; top.color = Color.white; }
            Sprite clock = UiSprites.Get("ic_clock");
            if (clock != null)
            {
                Image ic = UiKit.Panel(top.transform, "Clock", Color.white, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, -78f), new Vector2(104f, -26f));
                ic.sprite = clock;
                ic.preserveAspect = true;
                ic.color = UiKit.Gold;
            }
            _timerText = UiKit.Label(top.transform, "Timer", "", font, 56, UiKit.TextLight, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(40f, 0f), new Vector2(-40f, -10f));
            _boatText = UiKit.Label(top.transform, "Boat", "", font, 22, new Color(0.92f, 0.86f, 0.72f), TextAnchor.LowerCenter, Vector2.zero, Vector2.one, new Vector2(30f, 30f), new Vector2(-30f, -8f));
            Image barBg = UiKit.Panel(top.transform, "HoldBar", new Color(1f, 1f, 1f, 0.2f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(40f, 10f), new Vector2(-40f, 26f));
            _holdBar = barBg.gameObject;
            _holdFill = UiKit.Panel(barBg.transform, "Fill", UiKit.Gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _holdFill.type = Image.Type.Filled;
            _holdFill.fillMethod = Image.FillMethod.Horizontal;
            _holdFill.sprite = null;
            _holdFill.fillAmount = 0f;
            _holdBar.SetActive(false);

            Image result = UiKit.Panel(safe, "ResultPanel", new Color(0f, 0f, 0f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _resultPanel = result.gameObject;
            Image card = UiKit.Decorate(UiKit.Panel(result.transform, "Card", UiKit.Paper, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-520f, -340f), new Vector2(520f, 340f)));
            _resultTitle = UiKit.Label(card.transform, "Title", "", font, 64, UiKit.Lacquer, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(30f, 30f), new Vector2(-30f, -30f));
            _resultBody = UiKit.Label(card.transform, "Body", "", font, 32, UiKit.TextDark, TextAnchor.MiddleCenter, Vector2.zero, Vector2.one, new Vector2(40f, 150f), new Vector2(-40f, -120f));
            _resultButton = UiKit.MakeButton(card.transform, "ResultButton", "Về lò rèn", font, 36, OnResultButton,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-230f, 30f), new Vector2(230f, 30f + 110f));
            _resultPanel.SetActive(false);
        }

        private void RefreshLife()
        {
            if (_session == null || _session.Service == null) return;
            LifeData l = _session.Service.Life;
            _lifeText.text = $"Đời thứ {l.generation} · Cấp {l.level} · MỘT MẠNG";
        }

        private void RefreshLoot()
        {
            if (_lootText == null || _session == null) return;
            MatchLoot loot = _session.Loot;
            var sb = new StringBuilder("Mang theo: ");
            sb.Append(SurvivalGame.FormatBundle(_session.Service.Config, loot.Carried));
            sb.Append("\nHạ: ").Append(loot.BotKills).Append(" hiệp khách · ").Append(loot.BeastKills).Append(" mãnh thú");
            _lootText.text = sb.ToString();
        }

        private void Update()
        {
            if (_session == null || _boatText == null) return;
            ExtractionPoint boat = _session.Extraction;
            if (boat != null && _holdBar != null)
            {
                bool extracting = boat.State == ExtractionState.Extracting;
                _holdBar.SetActive(extracting);
                if (extracting) _holdFill.fillAmount = boat.HoldProgress;
            }
            _statusTimer -= Time.deltaTime;
            if (_statusTimer > 0f) return;
            _statusTimer = statusInterval;
            _boatText.text = BoatStatus();
            if (_timerText != null) _timerText.text = TimerText();
        }

        /// <summary>Big countdown line (T-093): time until the boat lands, then the boarding state.</summary>
        public string TimerText()
        {
            ExtractionPoint boat = _session != null ? _session.Extraction : null;
            if (_session == null || boat == null || _session.Phase != MatchPhase.Playing) return "";
            switch (boat.State)
            {
                case ExtractionState.Closed:
                    int s = Mathf.CeilToInt(boat.TimeUntilOpen);
                    return $"{s / 60:00}:{s % 60:00}";
                case ExtractionState.Extracting:
                    return Mathf.RoundToInt(boat.HoldProgress * 100f) + "%";
                default:
                    return "BẾN MỞ";
            }
        }

        public string BoatStatus()
        {
            ExtractionPoint boat = _session != null ? _session.Extraction : null;
            if (_session == null || _session.Phase == MatchPhase.Dead) return "Tử trận";
            if (_session.Phase == MatchPhase.Extracted) return "Đã lên thuyền";
            if (boat == null) return "";
            float dist = _session.Player != null ? Vector3.Distance(_session.Player.transform.position, boat.transform.position) : 0f;
            switch (boat.State)
            {
                case ExtractionState.Closed:
                    int s = Mathf.CeilToInt(boat.TimeUntilOpen);
                    return $"Thuyền thoát hiểm cập bến sau {s / 60:00}:{s % 60:00}";
                case ExtractionState.Extracting:
                    return "Đang lên thuyền... đứng yên trong bến";
                default:
                    return _session.Cleared ? $"Đã hạ hết đối thủ! Ra bến ({dist:0} m)" : $"Thuyền đã cập bến · cách {dist:0} m";
            }
        }

        public void ShowDeath(LifeLostReport r)
        {
            if (_resultPanel == null) Build();
            _resultPanel.SetActive(true);
            _resultTitle.text = "TỬ TRẬN";
            var sb = new StringBuilder();
            sb.Append("Đời thứ ").Append(r.Generation).Append(" đã kết thúc. Một mạng, không làm lại.\n\n");
            sb.Append("Mất trắng: ").Append(r.Silver).Append(" bạc, ").Append(r.MaterialTotal).Append(" nguyên liệu, ")
              .Append(r.Weapons).Append(" binh khí, lò rèn cấp ").Append(r.ForgeLevel).Append(", cấp ").Append(r.Level).Append(".\n");
            sb.Append("Còn lại: các bí kíp rèn đã học, truyền cho đời sau.");
            _resultBody.text = sb.ToString();
            UiKit.SetButton(_resultButton, "Bắt đầu đời mới", true);
        }

        public void ShowEscape(ExtractionReport r)
        {
            if (_resultPanel == null) Build();
            _resultPanel.SetActive(true);
            _resultTitle.text = r.Cleared ? "TOÀN THẮNG · THOÁT HIỂM" : "THOÁT HIỂM";
            ProgressionConfig cfg = _session.Service.Config;
            var sb = new StringBuilder("Mang về: ").Append(SurvivalGame.FormatBundle(cfg, r.Banked)).Append('\n');
            if (r.LevelsGained > 0) sb.Append("Lên ").Append(r.LevelsGained).Append(" cấp: vào Tu luyện để chọn công phu.\n");
            foreach (var id in r.LearnedBlueprints)
            {
                BlueprintDef b = cfg.FindBlueprint(id);
                sb.Append("Học được bí kíp rèn ").Append(b != null ? b.displayName : id).Append("!\n");
            }
            if (r.LostWeaponUids.Count > 0) sb.Append("Đánh rơi ").Append(r.LostWeaponUids.Count).Append(" binh khí trong trận.\n");
            _resultBody.text = sb.ToString();
            UiKit.SetButton(_resultButton, "Về lò rèn", true);
        }

        private void OnResultButton()
        {
            if (_session != null) _session.ReturnToForge();
        }
    }
}
