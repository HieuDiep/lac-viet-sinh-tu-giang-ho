using System.Collections.Generic;
using LacViet.Combat;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Offline arena match: objective "defeat every opponent", a HUD with the player's health and the opponent count,
    /// and a victory/defeat panel with a real "Chơi lại" (replay) button that reloads the scene.
    /// The HUD is created at runtime so it needs no prefab; rules live in <see cref="ArenaMatchRules"/>.
    /// </summary>
    public sealed class ArenaMatch : MonoBehaviour
    {
        [SerializeField] private Fighter player;
        [SerializeField] private List<Fighter> opponents = new List<Fighter>();
        [SerializeField] private Font font;
        [SerializeField] private float freezeDelay = 1.2f;

        private ArenaMatchRules _rules;
        private Text _objective, _health, _title, _subtitle;
        private Image _healthFill;
        private GameObject _panel;
        private float _endTime = -1f;
        private int _shownDefeated = -1;
        private int _shownHealth = -1;

        public ArenaMatchRules Rules => _rules;
        public GameObject ResultPanel => _panel;
        public Button ReplayButton { get; private set; }

        public void Setup(Fighter playerFighter, List<Fighter> opponentFighters, Font uiFont)
        {
            player = playerFighter;
            opponents = opponentFighters;
            font = uiFont;
        }

        private void Awake()
        {
            Time.timeScale = 1f; // a reload after a frozen result screen must start unfrozen
        }

        private void Start()
        {
            _rules = new ArenaMatchRules(opponents.Count);
            BuildHud();
        }

        private void Update()
        {
            if (_rules == null || player == null) return;
            int alive = 0;
            for (int i = 0; i < opponents.Count; i++)
                if (opponents[i] != null && opponents[i].IsAlive) alive++;

            if (_rules.Tick(Time.deltaTime, player.IsAlive, alive)) ShowResult();
            RefreshHud();

            if (_endTime >= 0f && Time.timeScale > 0f && Time.unscaledTime - _endTime >= freezeDelay)
                Time.timeScale = 0f; // let the final blow / fall animation play, then freeze the arena
        }

        public void Replay()
        {
            Time.timeScale = 1f;
            Scene s = SceneManager.GetActiveScene();
            SceneManager.LoadScene(s.buildIndex >= 0 ? s.buildIndex : 0);
        }

        private void OnDestroy()
        {
            if (Time.timeScale == 0f) Time.timeScale = 1f;
        }

        private void ShowResult()
        {
            _endTime = Time.unscaledTime;
            bool win = _rules.Outcome == MatchOutcome.Victory;
            _title.text = win ? "CHIẾN THẮNG" : "THẤT BẠI";
            _title.color = win ? new Color(1f, 0.82f, 0.3f) : new Color(0.95f, 0.35f, 0.3f);
            _subtitle.text = win
                ? $"Ngài đã hạ gục cả {_rules.OpponentCount} cao thủ trong {Mathf.RoundToInt(_rules.ElapsedSeconds)} giây"
                : $"Ngài đã ngã xuống. Hạ gục {_rules.Defeated}/{_rules.OpponentCount} cao thủ";
            _panel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void RefreshHud()
        {
            if (_rules.Defeated != _shownDefeated)
            {
                _shownDefeated = _rules.Defeated;
                _objective.text = $"Nhiệm vụ: hạ gục các cao thủ   {_rules.Defeated}/{_rules.OpponentCount}";
            }
            if (player.Health == null) return;
            int hp = Mathf.CeilToInt(player.Health.Current);
            if (hp != _shownHealth)
            {
                _shownHealth = hp;
                _health.text = $"Máu {hp}/{Mathf.RoundToInt(player.Health.Max)}";
                _healthFill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(player.Health.Fraction), 1f);
            }
        }

        // ---------- HUD construction ----------

        private void BuildHud()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("MatchHud", typeof(RectTransform));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50; // above touch controls
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)canvasGo.transform;

            // Objective, top centre.
            _objective = MakeText(root, "Objective", 40, TextAnchor.MiddleCenter, Color.white);
            Place(_objective.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1100f, 70f));
            AddShadow(_objective);

            // Health bar, top left.
            var barBg = MakeImage(root, "HealthBar", new Color(0f, 0f, 0f, 0.55f));
            Place(barBg.rectTransform, new Vector2(0f, 1f), new Vector2(290f, -60f), new Vector2(460f, 44f));
            _healthFill = MakeImage(barBg.rectTransform, "Fill", new Color(0.8f, 0.15f, 0.12f, 0.9f));
            Stretch(_healthFill.rectTransform, new Vector2(4f, 4f), new Vector2(-4f, -4f));
            _health = MakeText(barBg.rectTransform, "Label", 28, TextAnchor.MiddleCenter, Color.white);
            Stretch(_health.rectTransform, Vector2.zero, Vector2.zero);

            // Result panel (hidden until the match ends).
            var dim = MakeImage(root, "ResultPanel", new Color(0f, 0f, 0f, 0.6f));
            Stretch(dim.rectTransform, Vector2.zero, Vector2.zero);
            _panel = dim.gameObject;
            _title = MakeText(dim.rectTransform, "Title", 110, TextAnchor.MiddleCenter, Color.white);
            Place(_title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1400f, 160f));
            AddShadow(_title);
            _subtitle = MakeText(dim.rectTransform, "Subtitle", 40, TextAnchor.MiddleCenter, Color.white);
            Place(_subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(1400f, 70f));

            var btnImg = MakeImage(dim.rectTransform, "ReplayButton", new Color(0.72f, 0.2f, 0.12f, 1f));
            Place(btnImg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -110f), new Vector2(440f, 130f));
            btnImg.raycastTarget = true;
            ReplayButton = btnImg.gameObject.AddComponent<Button>();
            ReplayButton.targetGraphic = btnImg;
            ReplayButton.onClick.AddListener(Replay);
            var btnText = MakeText(btnImg.rectTransform, "Label", 52, TextAnchor.MiddleCenter, Color.white);
            btnText.text = "Chơi lại";
            Stretch(btnText.rectTransform, Vector2.zero, Vector2.zero);
            _panel.SetActive(false);

            RefreshHud();
        }

        private Text MakeText(RectTransform parent, string name, int size, TextAnchor align, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.alignment = align;
            t.color = color;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        private static Image MakeImage(RectTransform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = offMin;
            rt.offsetMax = offMax;
        }

        private static void AddShadow(Text t)
        {
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = new Color(0f, 0f, 0f, 0.8f);
            s.effectDistance = new Vector2(3f, -3f);
        }
    }
}
