using System.Text;
using LacViet.Progression;
using UnityEngine;

namespace LacViet.Survival
{
    /// <summary>
    /// Holds the one <see cref="ProgressionService"/> shared by the forge hub and the match scene (survives scene loads).
    /// </summary>
    public static class SurvivalGame
    {
        public const string HubScene = "LoRen_Hub";
        public const string ArenaScene = "SinhTu_Arena";

        private static ProgressionService s_service;
        private static ProgressionConfig s_config;

        public static ProgressionService Service => s_service;

        /// <summary>Returns the shared service, creating it (and loading the save) on first use.</summary>
        public static ProgressionService GetOrCreate(ProgressionConfig config, IProfileStore store = null)
        {
            if (s_service != null && s_config == config) return s_service;
            s_config = config;
            s_service = new ProgressionService(config, store ?? new PlayerPrefsProfileStore());
            return s_service;
        }

        /// <summary>Tests: use a specific store.</summary>
        public static void Use(ProgressionService service)
        {
            s_service = service;
            s_config = service != null ? service.Config : null;
        }

        public static void Clear()
        {
            s_service = null;
            s_config = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear(); // fast enter-play-mode without domain reload

        // ---------------- Text helpers ----------------

        private const string Missing = "#ff8a73";

        /// <summary>"30 bạc · 4 Đồng · 2 Tre"; amounts the player lacks are tinted.</summary>
        public static string FormatCost(ProgressionService s, Cost cost, float multiplier = 1f)
        {
            if (cost == null) return "";
            var sb = new StringBuilder();
            int silver = ProgressionService.Scaled(cost.silver, multiplier);
            if (silver > 0) Append(sb, silver + " bạc", s != null && s.Life.silver < silver);
            if (cost.materials != null)
                foreach (var m in cost.materials)
                {
                    int n = ProgressionService.Scaled(m.amount, multiplier);
                    Append(sb, n + " " + (s != null ? s.Config.MaterialName(m.materialId) : m.materialId), s != null && s.GetMaterial(m.materialId) < n);
                }
            return sb.Length > 0 ? sb.ToString() : "Miễn phí";
        }

        private static void Append(StringBuilder sb, string part, bool missing)
        {
            if (sb.Length > 0) sb.Append(" · ");
            if (missing) sb.Append("<color=").Append(Missing).Append('>').Append(part).Append("</color>");
            else sb.Append(part);
        }

        public static string FormatBundle(ProgressionConfig cfg, LootBundle b)
        {
            var sb = new StringBuilder();
            if (b.Silver > 0) sb.Append(b.Silver).Append(" bạc");
            foreach (var m in b.Materials)
            {
                if (sb.Length > 0) sb.Append(" · ");
                sb.Append(m.amount).Append(' ').Append(cfg != null ? cfg.MaterialName(m.materialId) : m.materialId);
            }
            if (b.Scrolls > 0) { if (sb.Length > 0) sb.Append(" · "); sb.Append(b.Scrolls).Append(" bí kíp"); }
            if (b.Xp > 0) { if (sb.Length > 0) sb.Append(" · "); sb.Append(b.Xp).Append(" kinh nghiệm"); }
            return sb.Length > 0 ? sb.ToString() : "Không có gì";
        }

        public static string Explain(ActionResult r)
        {
            switch (r)
            {
                case ActionResult.Ok: return "Thành công.";
                case ActionResult.NotEnough: return "Thiếu bạc hoặc nguyên liệu.";
                case ActionResult.ForgeTooLow: return "Lò rèn chưa đủ cấp.";
                case ActionResult.MaxLevel: return "Đã đạt mức tối đa.";
                case ActionResult.ArmoryFull: return "Kho binh khí đã đầy. Nung chảy bớt binh khí cũ.";
                case ActionResult.UnknownBlueprint: return "Chưa có bí kíp rèn món này. Hạ thuồng luồng hoặc cao thủ để tìm bí kíp.";
                case ActionResult.InMatch: return "Đang trong trận.";
                case ActionResult.LoadoutFull: return "Hành trang đã đủ binh khí. Cất bớt một món.";
                default: return "Không thực hiện được.";
            }
        }
    }
}
