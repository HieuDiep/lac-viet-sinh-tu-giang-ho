using System.Collections.Generic;
using System.Text;
using LacViet.Progression;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LacViet.Survival.UI
{
    public enum HubTab { Forge = 0, Smith = 1, Armory = 2, Training = 3, Legacy = 4 }

    /// <summary>
    /// The village forge hub between matches (GAME_DESIGN §11): upgrade the forge, forge weapons by tier, refine and pick
    /// the loadout, spend level-up picks, see what survives death, and enter a one-life match.
    /// Every button calls the real <see cref="ProgressionService"/>; nothing is a mock. Landscape, touch-sized (≥ 88 px).
    /// </summary>
    public sealed class ForgeHubScreen : MonoBehaviour
    {
        [SerializeField] private ProgressionConfig config;
        [SerializeField] private Font font;
        [Tooltip("Off in tests: Vào trận does not load the arena scene.")]
        [SerializeField] private bool loadScenes = true;

        private ProgressionService _svc;
        private HubTab _tab = HubTab.Smith;
        private string _tierId;
        private string _message = "";

        private Text _header;
        private Text _wallet;
        private Text _messageText;
        private Text _loadoutText;
        private RectTransform _content;
        private readonly Dictionary<string, Button> _buttons = new Dictionary<string, Button>();
        private readonly List<GameObject> _contentChildren = new List<GameObject>();

        public HubTab Tab => _tab;
        public string Message => _message;
        public ProgressionService Service => _svc;
        public int EnterMatchRequests { get; private set; }
        public bool LoadScenes { get => loadScenes; set => loadScenes = value; }

        public void Setup(ProgressionConfig progression, Font uiFont)
        {
            config = progression;
            font = uiFont;
        }

        private void Start()
        {
            if (_svc == null && config != null) Bind(SurvivalGame.GetOrCreate(config));
        }

        public void Bind(ProgressionService service)
        {
            if (_svc != null) _svc.Changed -= Refresh;
            _svc = service;
            _svc.Changed += Refresh;
            if (_header == null) Build();
            if (_svc.LastLifeLost != null)
            {
                LifeLostReport r = _svc.LastLifeLost;
                _message = r.Cause == DeathCause.Abandoned
                    ? $"Đời thứ {r.Generation} bỏ trận giữa chừng nên tính là tử trận. Bắt đầu lại từ đầu."
                    : $"Đời thứ {r.Generation} đã tử trận. Mọi thứ về con số không, chỉ còn bí kíp rèn.";
                _svc.AcknowledgeReports();
            }
            else if (_svc.LastExtraction != null)
            {
                _message = _svc.Life.pendingTalentPicks > 0 ? "Thoát hiểm thành công! Có điểm tu luyện chưa dùng." : "Thoát hiểm thành công!";
                if (_svc.Life.pendingTalentPicks > 0) _tab = HubTab.Training;
                _svc.AcknowledgeReports();
            }
            Refresh();
        }

        private void OnDestroy()
        {
            if (_svc != null) _svc.Changed -= Refresh;
        }

        public Button FindButton(string name) => _buttons.TryGetValue(name, out Button b) ? b : null;

        public void ShowTab(HubTab tab)
        {
            _tab = tab;
            _message = "";
            Refresh();
        }

        public void SelectTier(string tierId)
        {
            _tierId = tierId;
            Refresh();
        }

        // ---------------- Static layout ----------------

        private void Build()
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            UiKit.EnsureEventSystem();
            RectTransform safe = UiKit.CreateCanvas(transform, "ForgeHubCanvas", 10, out _);
            UiKit.Panel(safe, "Backdrop", new Color(0.16f, 0.11f, 0.08f, 1f), Vector2.zero, Vector2.one, new Vector2(-400f, -400f), new Vector2(400f, 400f));

            Image header = UiKit.Panel(safe, "Header", UiKit.Ink, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -130f), Vector2.zero);
            _header = UiKit.Label(header.transform, "Title", "", font, 40, UiKit.Gold, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(24f, 8f), new Vector2(-24f, -10f));
            _wallet = UiKit.Label(header.transform, "Wallet", "", font, 28, UiKit.TextLight, TextAnchor.LowerLeft, Vector2.zero, Vector2.one, new Vector2(24f, 10f), new Vector2(-24f, -60f));

            string[] tabNames = { "Lò rèn", "Rèn binh khí", "Kho binh khí", "Tu luyện", "Truyền thừa" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                HubTab tab = (HubTab)i;
                float top = -150f - i * 125f;
                _buttons["Btn_Tab_" + tab] = UiKit.MakeButton(safe, "Btn_Tab_" + tab, tabNames[i], font, 32, () => ShowTab(tab),
                    new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, top - 110f), new Vector2(330f, top));
            }

            Image content = UiKit.Decorate(UiKit.Panel(safe, "Content", UiKit.Paper, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(350f, 90f), new Vector2(-500f, -150f)));
            _content = (RectTransform)content.transform;

            Image side = UiKit.Decorate(UiKit.Panel(safe, "Loadout", UiKit.Ink, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-480f, 90f), new Vector2(-20f, -150f)));
            UiKit.Label(side.transform, "LoadoutTitle", "HÀNH TRANG", font, 34, UiKit.Gold, TextAnchor.UpperCenter, Vector2.zero, Vector2.one, new Vector2(16f, 16f), new Vector2(-16f, -16f));
            _loadoutText = UiKit.Label(side.transform, "LoadoutText", "", font, 28, UiKit.TextLight, TextAnchor.UpperLeft, Vector2.zero, Vector2.one, new Vector2(24f, 260f), new Vector2(-24f, -70f));
            UiKit.Label(side.transform, "Warning", "MỘT MẠNG: chết là mất hết bạc, nguyên liệu, binh khí, lò rèn và cấp độ.", font, 24,
                new Color(1f, 0.6f, 0.5f), TextAnchor.LowerCenter, Vector2.zero, Vector2.one, new Vector2(20f, 150f), new Vector2(-20f, -70f));
            _buttons["Btn_EnterMatch"] = UiKit.MakeButton(side.transform, "Btn_EnterMatch", "VÀO TRẬN", font, 44, EnterMatch,
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(20f, 20f), new Vector2(-20f, 140f));

            _messageText = UiKit.Label(safe, "Message", "", font, 28, UiKit.TextLight, TextAnchor.MiddleCenter, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(350f, 10f), new Vector2(-500f, 80f));
        }

        // ---------------- Refresh ----------------

        private bool _refreshing;
        private bool _refreshAgain;

        private void Refresh()
        {
            if (_svc == null || _header == null) return;
            // Some reads save (talent offers are rolled once and stored), which raises Changed → Refresh again.
            if (_refreshing) { _refreshAgain = true; return; }
            _refreshing = true;
            try
            {
                do
                {
                    _refreshAgain = false;
                    RefreshNow();
                } while (_refreshAgain);
            }
            finally { _refreshing = false; }
        }

        private void RefreshNow()
        {
            LifeData l = _svc.Life;
            string xp = _svc.AtMaxLevel ? "tối đa" : $"{l.xp}/{_svc.XpToNext}";
            _header.text = $"LÒ RÈN LÀNG  ·  Đời thứ {l.generation}  ·  Cấp {l.level} ({xp} kinh nghiệm)";
            var sb = new StringBuilder().Append(l.silver).Append(" bạc");
            foreach (var m in _svc.Config.materials) sb.Append("   ").Append(m.displayName).Append(": ").Append(_svc.GetMaterial(m.id));
            _wallet.text = sb.ToString();
            _messageText.text = _message;

            var lo = new StringBuilder();
            if (l.loadout.Count == 0) lo.Append("Tay không.\nRèn hoặc chọn binh khí trong Kho.");
            foreach (int uid in l.loadout)
            {
                OwnedWeapon w = _svc.FindWeapon(uid);
                if (w != null) lo.Append("• ").Append(_svc.WeaponName(w)).Append('\n');
            }
            lo.Append("\nKhí huyết +").Append(_svc.StatBonus(StatKind.MaxHealth)).Append("  Thể lực +").Append(_svc.StatBonus(StatKind.MaxStamina))
              .Append("\nGiáp +").Append(_svc.StatBonus(StatKind.StartArmor)).Append("  Lực tay +").Append(_svc.StatBonus(StatKind.DamagePercent)).Append('%');
            _loadoutText.text = lo.ToString();

            for (int i = 0; i < 5; i++)
            {
                HubTab t = (HubTab)i;
                Button b = _buttons["Btn_Tab_" + t];
                UiKit.SetButton(b, null, true, t == _tab ? UiKit.Gold : UiKit.Lacquer);
            }

            ClearContent();
            switch (_tab)
            {
                case HubTab.Forge: BuildForgeTab(); break;
                case HubTab.Smith: BuildSmithTab(); break;
                case HubTab.Armory: BuildArmoryTab(); break;
                case HubTab.Training: BuildTrainingTab(); break;
                case HubTab.Legacy: BuildLegacyTab(); break;
            }
        }

        private void ClearContent()
        {
            foreach (var go in _contentChildren)
            {
                if (go == null) continue;
                foreach (var b in go.GetComponentsInChildren<Button>(true)) _buttons.Remove(b.name);
                go.SetActive(false);
                Destroy(go);
            }
            _contentChildren.Clear();
        }

        private RectTransform Row(int index, float height = 100f, float top = 20f)
        {
            float y = -top - index * (height + 8f);
            RectTransform r = UiKit.Rect(_content, "Row" + index, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(20f, y - height), new Vector2(-20f, y));
            r.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.06f);
            _contentChildren.Add(r.gameObject);
            return r;
        }

        private Text RowText(RectTransform row, string text, float rightInset)
            => UiKit.Label(row, "Text", text, font, 28, UiKit.TextDark, TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(16f, 4f), new Vector2(-rightInset, -4f));

        private Button RowButton(RectTransform row, string name, string label, bool enabled, UnityEngine.Events.UnityAction action, float right, float width = 230f)
        {
            Button b = UiKit.MakeButton(row, name, label, font, 28, action, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-right - width, 6f), new Vector2(-right, -6f));
            UiKit.SetButton(b, label, enabled);
            _buttons[name] = b;
            return b;
        }

        private void Act(ActionResult r, string success)
        {
            _message = r == ActionResult.Ok ? success : SurvivalGame.Explain(r);
            Refresh();
        }

        // ---------------- Tabs ----------------

        private void BuildForgeTab()
        {
            int lvl = _svc.ForgeLevel;
            ForgeLevelDef cur = _svc.Config.forgeLevels[lvl - 1];
            var unlocked = new StringBuilder();
            foreach (var t in _svc.Config.tiers)
                unlocked.Append(t.displayName).Append(t.requiredForgeLevel <= lvl ? " (đã mở)   " : $" (lò cấp {t.requiredForgeLevel})   ");
            RowText(Row(0, 90f), $"Lò rèn cấp {lvl}: {cur.title}. Tinh luyện tối đa +{_svc.RefineCap}.", 20f);
            RowText(Row(1, 90f), "Rèn được: " + unlocked, 20f);
            if (_svc.ForgeAtMax)
            {
                RowText(Row(2, 100f), "Lò rèn đã đạt cấp cao nhất.", 20f);
                return;
            }
            ForgeLevelDef next = _svc.Config.forgeLevels[lvl];
            RectTransform row = Row(2, 110f);
            RowText(row, $"Lên cấp {lvl + 1} ({next.title}): {SurvivalGame.FormatCost(_svc, next.upgradeCost)}", 300f);
            RowButton(row, "Btn_UpgradeForge", "Nâng cấp lò", _svc.CanAfford(next.upgradeCost),
                () => Act(_svc.UpgradeForge(), $"Lò rèn đã lên cấp {_svc.ForgeLevel}!"), 16f, 270f);
        }

        private void BuildSmithTab()
        {
            WeaponTierDef[] tiers = _svc.Config.tiers;
            if (_tierId == null || _svc.Config.FindTier(_tierId) == null) _tierId = tiers[0].id;

            RectTransform tierRow = Row(0, 100f);
            float w = 1f / tiers.Length;
            for (int i = 0; i < tiers.Length; i++)
            {
                WeaponTierDef t = tiers[i];
                bool unlocked = _svc.ForgeLevel >= t.requiredForgeLevel;
                string label = unlocked ? t.displayName : $"{t.displayName} (lò {t.requiredForgeLevel})";
                string id = t.id;
                Button b = UiKit.MakeButton(tierRow, "Btn_Tier_" + id, label, font, 28, () => SelectTier(id),
                    new Vector2(i * w, 0f), new Vector2((i + 1) * w, 1f), new Vector2(6f, 6f), new Vector2(-6f, -6f));
                UiKit.SetButton(b, label, true, id == _tierId ? UiKit.Gold : (unlocked ? UiKit.Lacquer : UiKit.Disabled));
                _buttons[b.name] = b;
            }

            WeaponTierDef tier = _svc.Config.FindTier(_tierId);
            BlueprintDef[] bps = _svc.Config.blueprints;
            for (int i = 0; i < bps.Length; i++)
            {
                BlueprintDef bp = bps[i];
                RectTransform row = Row(i + 1, 100f);
                ActionResult can = _svc.CanForge(bp.id, tier.id);
                string dmg = bp.baseWeapon != null && bp.baseWeapon.ComboLength > 0
                    ? $" · sát thương {bp.baseWeapon.combo[0].damage * tier.damageMultiplier * _svc.BareHandsDamageMultiplier:0}" : "";
                string text = _svc.KnowsBlueprint(bp.id)
                    ? $"{bp.displayName} {tier.displayName}{dmg}\n{SurvivalGame.FormatCost(_svc, tier.forgeCost, bp.costMultiplier)}"
                    : $"{bp.displayName}: chưa có bí kíp rèn";
                RowText(row, text, 260f);
                string label = can == ActionResult.UnknownBlueprint ? "Chưa biết" : can == ActionResult.ForgeTooLow ? "Lò chưa đủ" : "Rèn";
                string bpId = bp.id, tierId = tier.id;
                RowButton(row, "Btn_Forge_" + bp.id, label, can == ActionResult.Ok, () =>
                {
                    ActionResult r = _svc.Forge(bpId, tierId, out OwnedWeapon made);
                    Act(r, made != null ? $"Đã rèn xong {_svc.WeaponName(made)}!" : "");
                }, 16f);
            }
        }

        private void BuildArmoryTab()
        {
            List<OwnedWeapon> weapons = _svc.Life.weapons;
            RowText(Row(0, 70f), $"Kho {weapons.Count}/{_svc.Config.armorySize} · Hành trang {_svc.Life.loadout.Count}/{_svc.Config.loadoutSlots} · Tinh luyện tối đa +{_svc.RefineCap}", 20f);
            if (weapons.Count == 0)
            {
                RowText(Row(1, 100f, 30f), "Chưa có binh khí nào. Sang \"Rèn binh khí\" để rèn món đầu tiên.", 20f);
                return;
            }
            for (int i = 0; i < weapons.Count; i++)
            {
                OwnedWeapon w = weapons[i];
                int uid = w.uid;
                RectTransform row = Row(i + 1, 100f, 30f);
                ActionResult canRefine = _svc.CanRefine(uid);
                string refineCost = w.refine < _svc.RefineCap ? SurvivalGame.FormatCost(_svc, _svc.RefineCost(w)) : "đã tối đa với lò hiện tại";
                RowText(row, $"{_svc.WeaponName(w)} · x{_svc.WeaponDamageMultiplier(w):0.00} sát thương\nTinh luyện: {refineCost}", 650f);
                bool carried = _svc.InLoadout(uid);
                RowButton(row, "Btn_Salvage_" + uid, "Nung", true, () => Act(_svc.Salvage(uid), "Đã nung chảy, thu lại một nửa nguyên liệu."), 16f, 140f);
                RowButton(row, "Btn_Loadout_" + uid, carried ? "Cất" : "Mang", true, () => Act(_svc.ToggleLoadout(uid), carried ? "Đã cất vào kho." : "Đã cho vào hành trang."), 166f, 200f);
                RowButton(row, "Btn_Refine_" + uid, "Tinh luyện", canRefine == ActionResult.Ok, () => Act(_svc.Refine(uid), $"Tinh luyện thành công: {_svc.WeaponName(_svc.FindWeapon(uid))}"), 376f, 260f);
            }
        }

        private void BuildTrainingTab()
        {
            LifeData l = _svc.Life;
            string xp = _svc.AtMaxLevel ? "đã tối đa" : $"{l.xp}/{_svc.XpToNext} kinh nghiệm tới cấp {l.level + 1}";
            RowText(Row(0, 80f), $"Cấp {l.level} · {xp}. Kinh nghiệm có được khi hạ mãnh thú và hiệp khách rồi thoát hiểm.", 20f);
            if (l.pendingTalentPicks <= 0)
            {
                RowText(Row(1, 100f), "Chưa có điểm tu luyện. Lên cấp để chọn công phu mới.", 20f);
            }
            else
            {
                RowText(Row(1, 70f), $"Còn {l.pendingTalentPicks} lần chọn công phu. Chọn một:", 20f);
                IReadOnlyList<string> offered = _svc.OfferedTalents;
                for (int i = 0; i < offered.Count; i++)
                {
                    TalentDef t = _svc.Config.FindTalent(offered[i]);
                    int index = i;
                    RectTransform row = Row(i + 2, 100f);
                    Button b = UiKit.MakeButton(row, "Btn_Talent_" + i, t != null ? t.displayName : offered[i], font, 32,
                        () => Act(_svc.ChooseTalent(index), "Đã luyện thành công phu mới."), Vector2.zero, Vector2.one, new Vector2(6f, 6f), new Vector2(-6f, -6f));
                    _buttons[b.name] = b;
                }
            }
            var learned = new StringBuilder("Đã luyện: ");
            if (l.talents.Count == 0) learned.Append("chưa có");
            for (int i = 0; i < l.talents.Count; i++)
            {
                TalentDef t = _svc.Config.FindTalent(l.talents[i]);
                if (i > 0) learned.Append(", ");
                learned.Append(t != null ? t.displayName : l.talents[i]);
            }
            RowText(Row(6, 110f), learned.ToString(), 20f);
        }

        private void BuildLegacyTab()
        {
            LegacyData g = _svc.Legacy;
            var known = new StringBuilder();
            foreach (var b in _svc.Config.blueprints)
                known.Append(b.displayName).Append(_svc.KnowsBlueprint(b.id) ? " (đã học)   " : " (chưa)   ");
            RowText(Row(0, 110f), "Truyền thừa là thứ duy nhất còn lại sau khi chết: bí kíp rèn đã học và kỷ lục.", 20f);
            RowText(Row(1, 110f), "Bí kíp rèn: " + known, 20f);
            RowText(Row(2, 110f), $"Đã sống {g.lives} đời · tử trận {g.deaths} lần", 20f);
            RowText(Row(3, 110f), $"Kỷ lục: thoát hiểm {g.bestMatchesSurvived} trận liền · cấp {g.bestLevel} · hạ {g.bestKills} hiệp khách", 20f);
        }

        // ---------------- Match ----------------

        private void EnterMatch()
        {
            EnterMatchRequests++;
            if (loadScenes) SceneManager.LoadScene(SurvivalGame.ArenaScene);
        }
    }
}
