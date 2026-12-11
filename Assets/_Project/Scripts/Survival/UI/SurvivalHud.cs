using System.Text;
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

            Image left = UiKit.Panel(safe, "LifePanel", new Color(0f, 0f, 0f, 0.45f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -170f), new Vector2(640f, -20f));
            _lifeText = UiKit.Label(left.transform, "Life", "", font, 30, UiKit.Gold, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(16f, 8f), new Vector2(-16f, -8f));
            _lootText = UiKit.Label(left.transform, "Loot", "", font, 26, UiKit.TextLight, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(16f, 10f), new Vector2(-16f, -50f));

            Image top = UiKit.Panel(safe, "BoatPanel", new Color(0f, 0f, 0f, 0.45f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-330f, -120f), new Vector2(330f, -20f));
            _boatText = UiKit.Label(top.transform, "Boat", "", font, 28, UiKit.TextLight, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(12f, 30f), new Vector2(-12f, -8f));
            Image barBg = UiKit.Panel(top.transform, "HoldBar", new Color(1f, 1f, 1f, 0.2f), new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 10f), new Vector2(-20f, 28f));
            _holdBar = barBg.gameObject;
            _holdFill = UiKit.Panel(barBg.transform, "Fill", UiKit.Gold, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _holdFill.type = Image.Type.Filled;
            _holdFill.fillMethod = Image.FillMethod.Horizontal;
            _holdFill.sprite = null;
            _holdFill.fillAmount = 0f;
            _holdBar.SetActive(false);

            Image result = UiKit.Panel(safe, "ResultPanel", new Color(0f, 0f, 0f, 0.82f), Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _resultPanel = result.gameObject;
            Image card = UiKit.Panel(result.transform, "Card", UiKit.Paper, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-520f, -340f), new Vector2(520f, 340f));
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
