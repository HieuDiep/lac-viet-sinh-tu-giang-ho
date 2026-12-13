using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>
    /// T-093: where the one-life "Sinh Tử" match puts its things on the Hạ Long island, by landmark: rival camps,
    /// beast dens, supply jars and the escape landing. <see cref="Make"/> moves each to the nearest open ground
    /// (deterministic), so the scene builder and the EditMode tests see the same spots.
    /// </summary>
    public static class SinhTuSites
    {
        public static readonly string[] RivalLandmarks =
        {
            "chua_lien_tri", "hang_xuyen_thuy", "ruong_bac_thang", "mieu_son_than", "doi_thong", "rung_tre",
        };

        /// <summary>Beast id (BeastPresets) and the landmark its den is near.</summary>
        public static readonly (string beast, string landmark)[] Dens =
        {
            ("ho", "rung_tre"),
            ("ho", "doi_thong"),
            ("trau_rung", "ruong_bac_thang"),
            ("khi", "hang_xuyen_thuy"),
            ("khi", "dinh_bai_tho"),
            ("khi", "chua_lien_tri"),
            ("ran", "mieu_son_than"), // hươu sao has no model yet (T-085): its dens hold cobras
            ("ran", "doi_thong"),
            ("thuong_luong", "cua_van"),
        };

        public static readonly string[] JarLandmarks =
        {
            "lang_co", "chua_lien_tri", "dinh_bai_tho", "hang_xuyen_thuy", "ruong_bac_thang",
            "rung_tre", "doi_thong", "mieu_son_than", "bai_ti_top", "cua_van",
        };

        /// <summary>The escape boat waits on Bãi Ti Tốp, across the island from the village start.</summary>
        public const string LandingLandmark = "bai_ti_top";

        public sealed class Plan
        {
            public readonly List<MapPoint> Rivals = new List<MapPoint>();
            public readonly List<MapPoint> Dens = new List<MapPoint>();
            public readonly List<MapPoint> Jars = new List<MapPoint>();
            public MapPoint Landing;
        }

        public static Plan Make(HaLongLayout layout, float landingClearance = 4f)
        {
            var ground = new OpenGroundFinder(layout.Field, layout.Keepouts);
            foreach (SpawnPoint sp in layout.Spawns) ground.Reserve(sp.Point);
            var plan = new Plan();
            foreach (string id in RivalLandmarks) plan.Rivals.Add(ground.Find(Center(layout, id), 70f, 2f));
            foreach (var d in Dens) plan.Dens.Add(ground.Find(Center(layout, d.landmark), 70f, 3f));
            foreach (string id in JarLandmarks) plan.Jars.Add(ground.Find(Center(layout, id), 60f, 1.2f));
            plan.Landing = ground.Find(Center(layout, LandingLandmark), 60f, landingClearance);
            return plan;
        }

        private static MapPoint Center(HaLongLayout layout, string landmarkId)
        {
            foreach (ResolvedLandmark l in layout.Landmarks)
                if (l.Id == landmarkId) return l.Center;
            throw new InvalidOperationException("Unknown landmark " + landmarkId);
        }
    }
}
