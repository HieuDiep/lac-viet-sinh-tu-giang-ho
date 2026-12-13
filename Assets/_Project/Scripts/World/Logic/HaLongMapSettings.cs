using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>A round hill added to the island's rolling lowland.</summary>
    [Serializable]
    public struct HillSpec
    {
        public string name;
        public MapPoint center;
        public float height;
        public float radius;
        [UnityEngine.Tooltip("0 = smooth dome, 1 = craggy (extra noise scaled by height).")]
        public float ruggedness;
    }

    /// <summary>Flattens the ground to one height inside radius, blending back over blend metres.</summary>
    [Serializable]
    public struct FlatSpec
    {
        public string name;
        public MapPoint center;
        public float radius;
        public float blend;
        [UnityEngine.Tooltip("Absolute height; ignored when useNaturalHeight is set.")]
        public float height;
        [UnityEngine.Tooltip("Keep the height the terrain has at the centre (hill tops, cave floors).")]
        public bool useNaturalHeight;
    }

    /// <summary>Rice terraces: heights inside radius are quantised into steps.</summary>
    [Serializable]
    public struct TerraceSpec
    {
        public string name;
        public MapPoint center;
        public float radius;
        public float step;
    }

    /// <summary>A pond carved below the waterline (the sea plane at waterLevel fills it).</summary>
    [Serializable]
    public struct PondSpec
    {
        public string name;
        public MapPoint center;
        public float radius;
        public float depth;
        public float bank;
    }

    /// <summary>A polyline feature: stream (carved below water) or dirt path (painted).</summary>
    [Serializable]
    public struct LineSpec
    {
        public string name;
        public MapPoint[] points;
        public float halfWidth;
        [UnityEngine.Tooltip("Streams only: depth of the bed below the waterline.")]
        public float depth;
        [UnityEngine.Tooltip("Streams only: width of the sloping bank.")]
        public float bank;
    }

    public enum LandmarkKind
    {
        Village,
        BambooForest,
        RiceTerraces,
        Lookout,
        Cave,
        Pagoda,
        FishingVillage,
        Beach,
        SeaRocks,
        PineHill,
        Shrine,
    }

    /// <summary>A named place the player can discover (shown on entry; M4 mini-map uses the same list).</summary>
    [Serializable]
    public struct LandmarkSpec
    {
        public string id;
        public string displayName;
        public LandmarkKind kind;
        [UnityEngine.Tooltip("For offshore landmarks this is only a direction from the island centre.")]
        public MapPoint center;
        public float radius;
        [UnityEngine.Tooltip("> 0: placed this many metres out from the coastline along the centre's direction.")]
        public float offshore;
    }

    /// <summary>
    /// Every tunable number of the Hạ Long map, as plain serialisable data (wrapped by the HaLongMapConfig asset).
    /// <see cref="CreateDefault"/> is the designed map; the asset copies it once and can then be tuned in the Inspector.
    /// </summary>
    [Serializable]
    public sealed class HaLongMapSettings
    {
        [UnityEngine.Header("Grid")]
        public int seed = 1337;
        [UnityEngine.Tooltip("Terrain covers [-halfSize, halfSize] on x and z.")]
        public float halfSize = 640f;
        public float cellSize = 4f;
        public int chunkCells = 32;

        [UnityEngine.Header("Island and sea")]
        public float waterLevel = 0f;
        public float islandRadius = 450f;
        public float coastNoiseAmplitude = 50f;
        public float coastNoiseFrequency = 2.2f;
        public float beachWidth = 30f;
        public float beachTop = 1.2f;
        public float shoreDepth = 0.3f;
        [UnityEngine.Tooltip("Seabed depth kept inside the play boundary, so players can wade around the island.")]
        public float wadeDepth = 1.1f;
        public float deepDepth = 12f;
        [UnityEngine.Tooltip("Invisible wall radius = islandRadius + coastNoiseAmplitude + this.")]
        public float boundaryMargin = 60f;
        [UnityEngine.Tooltip("OutOfBoundsGuard: rescue a character this far below the wading sea floor.")]
        public float outOfBoundsDepth = 4f;
        [UnityEngine.Tooltip("OutOfBoundsGuard: rescue a character this far outside the play boundary.")]
        public float outOfBoundsMargin = 15f;

        [UnityEngine.Header("Lowland")]
        public float lowlandHeight = 5f;
        public float rollingAmplitude = 3f;
        public float rollingScale = 1f / 90f;

        [UnityEngine.Header("Features")]
        public List<HillSpec> hills = new List<HillSpec>();
        public List<TerraceSpec> terraces = new List<TerraceSpec>();
        public List<FlatSpec> flats = new List<FlatSpec>();
        public List<PondSpec> ponds = new List<PondSpec>();
        public List<LineSpec> streams = new List<LineSpec>();
        public List<LineSpec> paths = new List<LineSpec>();
        public List<LandmarkSpec> landmarks = new List<LandmarkSpec>();

        [UnityEngine.Header("Population")]
        public int spawnPointCount = 16;
        public float spawnMinSpacing = 110f;
        [UnityEngine.Tooltip("Multiplies every foliage density (lower on weak phones).")]
        public float foliageDensity = 1f;

        public float BoundaryRadius => islandRadius + coastNoiseAmplitude + boundaryMargin;
        public int CellsPerSide => (int)Math.Round(2f * halfSize / cellSize);
        public int ChunksPerSide => (CellsPerSide + chunkCells - 1) / chunkCells;

        public LandmarkSpec FindLandmark(LandmarkKind kind)
        {
            foreach (var l in landmarks)
                if (l.kind == kind) return l;
            throw new InvalidOperationException("No landmark of kind " + kind);
        }

        public IList<string> Validate()
        {
            var errors = new List<string>();
            if (cellSize <= 0f) errors.Add("cellSize must be > 0");
            if (chunkCells <= 0) errors.Add("chunkCells must be > 0");
            if (CellsPerSide % chunkCells != 0) errors.Add("2*halfSize/cellSize must be a multiple of chunkCells");
            if (BoundaryRadius >= halfSize) errors.Add("play boundary must lie inside the terrain");
            if (wadeDepth <= shoreDepth) errors.Add("wadeDepth must be deeper than shoreDepth");
            if (beachWidth <= 0f) errors.Add("beachWidth must be > 0");
            foreach (var s in streams)
                if (s.points == null || s.points.Length < 2) errors.Add($"stream {s.name} needs 2+ points");
            foreach (var p in paths)
                if (p.points == null || p.points.Length < 2) errors.Add($"path {p.name} needs 2+ points");
            var ids = new HashSet<string>();
            foreach (var l in landmarks)
                if (!ids.Add(l.id)) errors.Add($"duplicate landmark id {l.id}");
            return errors;
        }

        private static MapPoint P(float x, float z) => new MapPoint(x, z);

        /// <summary>The designed Hạ Long island (about 1 km across, 12 landmarks).</summary>
        public static HaLongMapSettings CreateDefault()
        {
            var s = new HaLongMapSettings();

            MapPoint village = P(-190f, 20f), bamboo = P(-200f, 285f), terraces = P(280f, 40f),
                     peak = P(210f, 300f), cave = P(40f, 150f), pagoda = P(-30f, -170f),
                     shrine = P(-330f, 170f), pines = P(160f, -230f);

            s.hills.Add(new HillSpec { name = "Núi Bài Thơ", center = peak, height = 42f, radius = 120f, ruggedness = 0.18f });
            s.hills.Add(new HillSpec { name = "Đồi ruộng", center = terraces, height = 24f, radius = 115f, ruggedness = 0.05f });
            s.hills.Add(new HillSpec { name = "Khối đá Xuyên Thủy", center = cave, height = 15f, radius = 85f, ruggedness = 0.3f });
            s.hills.Add(new HillSpec { name = "Đồi Tây", center = shrine, height = 16f, radius = 90f, ruggedness = 0.15f });
            s.hills.Add(new HillSpec { name = "Gò Nam", center = pines, height = 13f, radius = 85f, ruggedness = 0.1f });

            s.terraces.Add(new TerraceSpec { name = "Ruộng bậc thang", center = terraces, radius = 95f, step = 2.4f });

            s.flats.Add(new FlatSpec { name = "Làng", center = village, radius = 64f, blend = 30f, height = 6f });
            s.flats.Add(new FlatSpec { name = "Đỉnh", center = peak, radius = 10f, blend = 16f, useNaturalHeight = true });
            s.flats.Add(new FlatSpec { name = "Lòng hang", center = cave, radius = 16f, blend = 24f, useNaturalHeight = true });
            s.flats.Add(new FlatSpec { name = "Sân miếu", center = shrine, radius = 9f, blend = 12f, useNaturalHeight = true });
            s.flats.Add(new FlatSpec { name = "Sân chùa", center = pagoda, radius = 28f, blend = 18f, height = 3f });

            s.ponds.Add(new PondSpec { name = "Hồ sen", center = pagoda, radius = 9f, depth = 1.2f, bank = 2.5f });

            s.streams.Add(new LineSpec
            {
                name = "Suối Tre", halfWidth = 5f, depth = 0.9f, bank = 7f,
                points = new[] { P(-230f, 360f), P(-165f, 240f), P(-100f, 130f), P(-55f, 20f), P(-72f, -90f), P(-125f, -300f), P(-150f, -520f) },
            });

            const float pathWidth = 2.2f;
            s.paths.Add(new LineSpec { name = "Đường lên Bài Thơ", halfWidth = pathWidth,
                points = new[] { P(-126f, 20f), P(-40f, 60f), P(40f, 150f), P(130f, 230f), P(205f, 293f) } });
            s.paths.Add(new LineSpec { name = "Đường ra Ti Tốp", halfWidth = pathWidth,
                points = new[] { P(-190f, -44f), P(-120f, -110f), P(-30f, -140f), P(30f, -200f), P(50f, -300f), P(60f, -400f) } });
            s.paths.Add(new LineSpec { name = "Đường ra Cửa Vạn", halfWidth = pathWidth,
                points = new[] { P(-232f, -34f), P(-290f, -190f), P(-305f, -298f) } });
            s.paths.Add(new LineSpec { name = "Đường ruộng", halfWidth = pathWidth,
                points = new[] { P(40f, 150f), P(160f, 90f), P(280f, 40f), P(390f, -80f) } });
            s.paths.Add(new LineSpec { name = "Đường Gò Nam", halfWidth = pathWidth,
                points = new[] { P(50f, -300f), P(160f, -232f), P(300f, -150f), P(390f, -80f) } });
            s.paths.Add(new LineSpec { name = "Đường lên miếu", halfWidth = pathWidth,
                points = new[] { P(-252f, 30f), P(-300f, 110f), P(-326f, 162f) } });
            s.paths.Add(new LineSpec { name = "Đường rừng tre", halfWidth = pathWidth,
                points = new[] { P(-190f, 84f), P(-200f, 200f), P(-215f, 330f) } });

            s.landmarks.Add(new LandmarkSpec { id = "lang_co", displayName = "Làng Cổ Lạc Việt", kind = LandmarkKind.Village, center = village, radius = 85f });
            s.landmarks.Add(new LandmarkSpec { id = "rung_tre", displayName = "Rừng Tre Trúc Lâm", kind = LandmarkKind.BambooForest, center = bamboo, radius = 110f });
            s.landmarks.Add(new LandmarkSpec { id = "ruong_bac_thang", displayName = "Ruộng Bậc Thang", kind = LandmarkKind.RiceTerraces, center = terraces, radius = 95f });
            s.landmarks.Add(new LandmarkSpec { id = "dinh_bai_tho", displayName = "Đỉnh Bài Thơ", kind = LandmarkKind.Lookout, center = peak, radius = 45f });
            s.landmarks.Add(new LandmarkSpec { id = "hang_xuyen_thuy", displayName = "Hang Xuyên Thủy", kind = LandmarkKind.Cave, center = cave, radius = 40f });
            s.landmarks.Add(new LandmarkSpec { id = "chua_lien_tri", displayName = "Chùa Liên Trì", kind = LandmarkKind.Pagoda, center = pagoda, radius = 45f });
            s.landmarks.Add(new LandmarkSpec { id = "cua_van", displayName = "Làng Chài Cửa Vạn", kind = LandmarkKind.FishingVillage, center = P(-1f, -1f), radius = 70f, offshore = 22f });
            s.landmarks.Add(new LandmarkSpec { id = "doi_thong", displayName = "Đồi Thông Gò Nam", kind = LandmarkKind.PineHill, center = pines, radius = 70f });
            s.landmarks.Add(new LandmarkSpec { id = "mieu_son_than", displayName = "Miếu Sơn Thần", kind = LandmarkKind.Shrine, center = shrine, radius = 40f });
            s.landmarks.Add(new LandmarkSpec { id = "bai_ti_top", displayName = "Bãi Ti Tốp", kind = LandmarkKind.Beach, center = P(60f, -420f), radius = 75f });
            s.landmarks.Add(new LandmarkSpec { id = "hon_ga_choi", displayName = "Hòn Gà Chọi", kind = LandmarkKind.SeaRocks, center = P(1f, -0.25f), radius = 45f, offshore = 34f });
            s.landmarks.Add(new LandmarkSpec { id = "hon_trong_mai", displayName = "Hòn Trống Mái", kind = LandmarkKind.SeaRocks, center = P(0.62f, -1f), radius = 40f, offshore = 30f });
            return s;
        }
    }
}
