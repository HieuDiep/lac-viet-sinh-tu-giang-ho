using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>How a placed object collides.</summary>
    public enum PlacementCollider
    {
        None,
        /// <summary>Mesh collider on every mesh (buildings, rocks, piers, karsts).</summary>
        Mesh,
        /// <summary>Cheap capsule around the trunk/stems (trees, bamboo).</summary>
        Trunk,
    }

    /// <summary>Distance culling / LOD profile applied by the scene builder.</summary>
    public enum PlacementLod
    {
        None,
        Bamboo,
        Tree,
        Shrub,
        Grass,
        Rice,
        Prop,
    }

    /// <summary>One object to put in the world. Asset keys: "gen:Folder/Name" (Tools/artgen OBJ) or "kit:Name"
    /// (Quaternius Nature MegaKit FBX).</summary>
    public struct Placement
    {
        public string Asset;
        public string Group;
        public float X, Y, Z;
        public float Yaw;
        public float Scale;
        public PlacementCollider Collider;
        public PlacementLod Lod;
        /// <summary>Metres to sink the model below Y by its own height fraction (karst towers rising from the sea).</summary>
        public float SinkFraction;

        public MapPoint Point => new MapPoint(X, Z);

        public override string ToString() => $"{Asset} @ ({X:F1}, {Y:F1}, {Z:F1})";
    }

    /// <summary>A landmark with its final world position (offshore ones resolved against the coastline).</summary>
    public struct ResolvedLandmark
    {
        public string Id;
        public string DisplayName;
        public LandmarkKind Kind;
        public MapPoint Center;
        public float Radius;
    }

    public struct SpawnPoint
    {
        public float X, Y, Z;
        public float Yaw;
        public MapPoint Point => new MapPoint(X, Z);
    }

    /// <summary>
    /// Deterministic placement of everything on the Hạ Long island: landmark buildings, interiors, piers, bridges,
    /// karsts, bamboo, trees, rice, grass, and the 16 battle-royale spawn points. Pure C#: the scene builder turns the
    /// result into GameObjects and EditMode tests check the rules (nothing in water that shouldn't be, nothing on
    /// paths, buildings apart, spawns spread out).
    /// </summary>
    public sealed class HaLongLayout
    {
        public readonly List<Placement> Placements = new List<Placement>();
        public readonly List<ResolvedLandmark> Landmarks = new List<ResolvedLandmark>();
        public readonly List<SpawnPoint> Spawns = new List<SpawnPoint>();
        /// <summary>Footprints (centre, radius) kept clear of foliage and spawns.</summary>
        public readonly List<(MapPoint center, float radius)> Keepouts = new List<(MapPoint, float)>();

        /// <summary>Where the player starts (outside the village gate) and faces.</summary>
        public SpawnPoint PlayerStart;
        /// <summary>Spots for the M2 weapon pickups and test bots, near landmarks.</summary>
        public readonly List<SpawnPoint> PickupSpots = new List<SpawnPoint>();
        public readonly List<SpawnPoint> BotSpots = new List<SpawnPoint>();

        private readonly HaLongHeightField _f;
        private readonly HaLongMapSettings _s;
        private readonly Random _rng;

        public HaLongHeightField Field => _f;

        public HaLongLayout(HaLongHeightField field)
        {
            _f = field;
            _s = field.Settings;
            _rng = new Random(_s.seed);
        }

        public static HaLongLayout Generate(HaLongHeightField field)
        {
            var l = new HaLongLayout(field);
            l.ResolveLandmarks();
            l.BuildVillage();
            l.BuildPagoda();
            l.BuildLookout();
            l.BuildCave();
            l.BuildFishingVillage();
            l.BuildBeach();
            l.BuildSeaRocks();
            l.BuildPineHill();
            l.BuildShrine();
            l.BuildBridges();
            l.BuildSeaKarsts();
            l.ScatterBambooForest();
            l.ScatterVillageHedge();
            l.ScatterRice();
            l.ScatterTreesAndRocks();
            l.ScatterGroundCover();
            l.PickSpawns();
            return l;
        }

        // ================================================================== helpers

        private float Rand(float a, float b) => a + (float)_rng.NextDouble() * (b - a);
        private float H(MapPoint p) => _f.Height(p.x, p.z);

        public ResolvedLandmark Landmark(LandmarkKind kind)
        {
            foreach (var l in Landmarks) if (l.Kind == kind) return l;
            throw new InvalidOperationException("No landmark " + kind);
        }

        private void Add(string asset, string group, MapPoint p, float y, float yaw, float scale = 1f,
                         PlacementCollider col = PlacementCollider.Mesh, PlacementLod lod = PlacementLod.None, float sink = 0f)
        {
            Placements.Add(new Placement
            {
                Asset = asset, Group = group, X = p.x, Y = y, Z = p.z, Yaw = yaw, Scale = scale,
                Collider = col, Lod = lod, SinkFraction = sink,
            });
        }

        private void AddOnGround(string asset, string group, MapPoint p, float yaw, float scale = 1f,
                                 PlacementCollider col = PlacementCollider.Mesh, PlacementLod lod = PlacementLod.None,
                                 float sinkMetres = 0.05f)
            => Add(asset, group, p, H(p) - sinkMetres, yaw, scale, col, lod);

        /// <summary>Building on ground: sits at the lowest corner of its footprint so it never floats.</summary>
        private void AddBuilding(string asset, string group, MapPoint p, float yaw, float radius, float scale = 1f)
        {
            float lowest = float.MaxValue;
            for (int k = 0; k < 8; k++)
            {
                float a = k * (float)Math.PI / 4f;
                lowest = Math.Min(lowest, H(new MapPoint(p.x + (float)Math.Cos(a) * radius * 0.7f, p.z + (float)Math.Sin(a) * radius * 0.7f)));
            }
            lowest = Math.Min(lowest, H(p));
            Add(asset, group, p, lowest - 0.05f, yaw, scale);
            Keepouts.Add((p, radius));
        }

        /// <summary>Rotate a local offset (x right, z forward) by yaw degrees and add to origin.</summary>
        private static MapPoint Local(MapPoint origin, float yaw, float lx, float lz)
        {
            float r = yaw * MapMath.Deg2Rad;
            float c = (float)Math.Cos(r), s = (float)Math.Sin(r);
            return new MapPoint(origin.x + lx * c + lz * s, origin.z - lx * s + lz * c);
        }

        private bool InKeepout(MapPoint p, float extra)
        {
            foreach (var k in Keepouts)
                if (MapPoint.Distance(p, k.center) < k.radius + extra) return true;
            return false;
        }

        /// <summary>Common rejection rules for natural scatter.</summary>
        private bool FreeGround(MapPoint p, float maxSlope, float pathClear, float minHeight = 0.6f)
        {
            if (!_f.InsideBoundary(p.x, p.z)) return false;
            float h = H(p);
            if (h < _s.waterLevel + minHeight) return false;
            if (_f.SlopeDegrees(p.x, p.z) > maxSlope) return false;
            if (_f.DistanceToPaths(p) < pathClear) return false;
            if (_f.DistanceToStreams(p) < 2.5f) return false;
            if (InKeepout(p, 1.5f)) return false;
            return true;
        }

        private IEnumerable<MapPoint> JitteredGrid(MapPoint center, float radius, float spacing)
        {
            for (float z = center.z - radius; z <= center.z + radius; z += spacing)
            for (float x = center.x - radius; x <= center.x + radius; x += spacing)
            {
                var p = new MapPoint(x + Rand(-0.45f, 0.45f) * spacing, z + Rand(-0.45f, 0.45f) * spacing);
                if (MapPoint.Distance(p, center) <= radius) yield return p;
            }
        }

        // ================================================================== landmarks

        private void ResolveLandmarks()
        {
            foreach (LandmarkSpec spec in _s.landmarks)
            {
                MapPoint c = spec.offshore > 0f ? _f.CoastPoint(spec.center, spec.offshore) : spec.center;
                Landmarks.Add(new ResolvedLandmark
                {
                    Id = spec.id, DisplayName = spec.displayName, Kind = spec.kind, Center = c, Radius = spec.radius,
                });
            }
        }

        private void BuildVillage()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Village);
            MapPoint c = lm.Center;
            const string g = "LangCo";

            // Đình (communal house) north of the courtyard, banyan beside it, bronze drum inside.
            MapPoint dinh = new MapPoint(c.x, c.z + 19f);
            AddBuilding("gen:Architecture/Pavilion_Dinh", g, dinh, 180f, 4.6f, 1.25f);
            Add("gen:Props/Prop_TrongDong", g, dinh, H(dinh) + 0.45f, 30f, 1f);
            MapPoint banyan = new MapPoint(c.x + 15f, c.z + 23f);
            AddOnGround("kit:CommonTree_3", g, banyan, 40f, 2.4f, PlacementCollider.Trunk, PlacementLod.Tree, 0.2f);
            Keepouts.Add((banyan, 4f));
            MapPoint well = new MapPoint(c.x - 11f, c.z - 7f);
            AddBuilding("gen:Props/Prop_Gieng", g, well, 0f, 1.6f);

            // Ring of nhà ba gian facing the courtyard; the east side stays open for the gate road.
            float[] angles = { 45f, 78f, 112f, 146f, 180f, 214f, 248f, 282f, 316f };
            for (int i = 0; i < angles.Length; i++)
            {
                float a = angles[i] * MapMath.Deg2Rad;
                var p = new MapPoint(c.x + (float)Math.Cos(a) * 38f, c.z + (float)Math.Sin(a) * 38f);
                if (_f.DistanceToPaths(p) < 7f) continue;
                float yaw = MapMath.YawOf(c - p);           // front (+z) faces the courtyard
                string house = i % 2 == 0 ? "gen:Architecture/House_NhaBaGian" : "gen:Architecture/House_NhaBaGian_B";
                AddBuilding(house, g, p, yaw, 6.2f);
                float baseY = Placements[Placements.Count - 1].Y;
                // yard: water jars beside the porch, a conical hat on the step
                MapPoint j1 = Local(p, yaw, -5.6f, 2.6f), j2 = Local(p, yaw, -5.9f, 1.7f);
                Add("gen:Props/Prop_Chum", g, j1, H(j1) - 0.03f, yaw + 20f, 1f, PlacementCollider.Mesh, PlacementLod.Prop);
                Add("gen:Props/Prop_Chum", g, j2, H(j2) - 0.03f, yaw + 75f, 0.9f, PlacementCollider.Mesh, PlacementLod.Prop);
                if (i % 3 == 0)
                {
                    MapPoint hat = Local(p, yaw, 0.9f, 4.35f);
                    Add("gen:Props/Prop_NonLa", g, hat, baseY + 0.42f, yaw + 40f, 1f, PlacementCollider.None, PlacementLod.Prop);
                }
            }

            // Village gate where the road to Bài Thơ leaves the village (passage along local z = east-west).
            MapPoint gate = new MapPoint(c.x + 63f, c.z);
            AddBuilding("gen:Architecture/Gate_CongLang", g, gate, 90f, 4.2f);
            PlayerStart = new SpawnPoint { X = c.x + 74f, Y = H(new MapPoint(c.x + 74f, c.z)) + 0.1f, Z = c.z, Yaw = -90f };
            PickupSpots.Add(Spot(new MapPoint(c.x + 70f, c.z + 3f)));
            PickupSpots.Add(Spot(new MapPoint(c.x + 70f, c.z - 3f)));
            PickupSpots.Add(Spot(new MapPoint(c.x + 4f, c.z - 4f)));
            BotSpots.Add(Spot(new MapPoint(c.x + 6f, c.z + 6f)));
            BotSpots.Add(Spot(new MapPoint(c.x - 20f, c.z - 18f)));
        }

        private SpawnPoint Spot(MapPoint p, float yaw = 0f) => new SpawnPoint { X = p.x, Y = H(p) + 0.1f, Z = p.z, Yaw = yaw };

        private void BuildPagoda()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Pagoda);
            MapPoint c = lm.Center;
            const string g = "ChuaLienTri";
            // The pagoda stands in the pond (pivot at the waterline); its bridge runs north (+z) to the bank.
            Add("gen:Architecture/Pagoda_ChuaMotCot", g, c, _s.waterLevel, 0f);
            Keepouts.Add((c, 13f));
            Keepouts.Add((new MapPoint(c.x, c.z + 9f), 3f));
            MapPoint hall = new MapPoint(c.x, c.z - 25f);
            AddBuilding("gen:Architecture/House_NhaBaGian_B", g, hall, 0f, 6.2f);
            foreach (var off in new[] { new MapPoint(-17f, 8f), new MapPoint(16f, -6f), new MapPoint(-14f, -14f) })
            {
                MapPoint t = c + off;
                AddOnGround("kit:CommonTree_1", g, t, Rand(0, 360), 1.5f, PlacementCollider.Trunk, PlacementLod.Tree, 0.2f);
                Keepouts.Add((t, 2.5f));
            }
            PickupSpots.Add(Spot(new MapPoint(c.x + 3f, c.z + 15f)));
        }

        private void BuildLookout()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Lookout);
            MapPoint c = lm.Center;
            const string g = "DinhBaiTho";
            AddBuilding("gen:Architecture/Pavilion_Dinh", g, c, 20f, 4.2f);
            Add("gen:Props/Prop_TrongDong", g, c, Placements[Placements.Count - 1].Y + 0.45f, 0f);
            for (int k = 0; k < 6; k++)
            {
                float a = k * 60f * MapMath.Deg2Rad + 0.4f;
                MapPoint p = new MapPoint(c.x + (float)Math.Cos(a) * Rand(18f, 30f), c.z + (float)Math.Sin(a) * Rand(18f, 30f));
                if (_f.DistanceToPaths(p) < 3f) continue;
                AddOnGround("kit:Pine_" + (1 + k % 5), g, p, Rand(0, 360), Rand(1.1f, 1.5f), PlacementCollider.Trunk, PlacementLod.Tree, 0.2f);
                Keepouts.Add((p, 2f));
            }
            PickupSpots.Add(Spot(new MapPoint(c.x - 6f, c.z - 6f)));
        }

        private void BuildCave()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Cave);
            MapPoint c = lm.Center;
            const string g = "HangXuyenThuy";
            // Passage (local z) follows the path through the cave.
            float yaw = MapMath.YawOf(new MapPoint(90f, 85f));
            Add("gen:Nature/Karst_Arch", g, c, H(c) - 0.3f, yaw);
            Keepouts.Add((Local(c, yaw, 10.5f, 0f), 7.5f));
            Keepouts.Add((Local(c, yaw, -10.5f, 0f), 7.5f));
            string[] towers = { "Karst_Tower_C", "Karst_Tower_A", "Karst_Tower_C", "Karst_Islet", "Karst_Tower_A" };
            float[] ang = { 20f, 110f, 160f, 250f, 300f };
            for (int i = 0; i < towers.Length; i++)
            {
                float a = ang[i] * MapMath.Deg2Rad;
                MapPoint p = new MapPoint(c.x + (float)Math.Cos(a) * Rand(34f, 52f), c.z + (float)Math.Sin(a) * Rand(34f, 52f));
                if (_f.DistanceToPaths(p) < 14f) continue;
                Add("gen:Nature/" + towers[i], g, p, H(p) - 2.5f, Rand(0, 360), Rand(0.45f, 0.7f));
                Keepouts.Add((p, 9f));
            }
            PickupSpots.Add(Spot(Local(c, yaw, 0f, 6f)));
            BotSpots.Add(Spot(Local(c, yaw, 0f, -20f)));
        }

        private void BuildFishingVillage()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.FishingVillage);
            const string g = "CuaVan";
            LandmarkSpec spec = default(LandmarkSpec);
            foreach (var l in _s.landmarks) if (l.kind == LandmarkKind.FishingVillage) spec = l;
            MapPoint dir = spec.center.Normalized;
            MapPoint shore = _f.CoastPoint(dir, -3f);
            float yaw = MapMath.YawOf(dir);
            // Two 24 m pier sections run out to sea (pier model is centred and along local x: rotate by yaw - 90).
            for (int k = 0; k < 2; k++)
                Add("gen:Architecture/Pier_CauTau", g, shore + dir * (12f + k * 24f), _s.waterLevel, yaw - 90f);
            // Floating houses either side of the pier, decks touching the pier edge.
            float[] along = { 9f, 21f, 33f, 45f };
            MapPoint side = new MapPoint(dir.z, -dir.x);
            for (int i = 0; i < along.Length; i++)
            {
                for (int sgn = -1; sgn <= 1; sgn += 2)
                {
                    if (i == 0 && sgn < 0) continue;
                    MapPoint p = shore + dir * along[i] + side * (sgn * 5.35f);
                    // door (+z) faces the pier
                    Add("gen:Architecture/House_NhaSanChai", g, p, _s.waterLevel, MapMath.YawOf(side * -sgn));
                    Keepouts.Add((p, 5.4f));
                }
            }
            for (int i = 0; i < 7; i++)
            {
                MapPoint p = shore + dir * Rand(14f, 60f) + side * (Rand(9f, 22f) * (i % 2 == 0 ? 1f : -1f));
                Add("gen:Props/Boat_ThuyenThung", g, p, _s.waterLevel - 0.05f, Rand(0, 360), 1f, PlacementCollider.Mesh, PlacementLod.Prop);
            }
            for (int i = 0; i < 3; i++)
            {
                MapPoint p = shore + dir * (16f + i * 15f) + side * (i % 2 == 0 ? 13f : -14f);
                Add("gen:Props/Boat_ThuyenNan", g, p, _s.waterLevel - 0.1f, yaw + Rand(-25, 25), 1f, PlacementCollider.Mesh, PlacementLod.Prop);
            }
            Landmarks[Landmarks.IndexOf(lm)] = new ResolvedLandmark
            {
                Id = lm.Id, DisplayName = lm.DisplayName, Kind = lm.Kind, Center = shore + dir * 24f, Radius = lm.Radius,
            };
            MapPoint pick = shore + dir * 26f;
            PickupSpots.Add(new SpawnPoint { X = pick.x, Y = _s.waterLevel + 0.85f, Z = pick.z });
        }

        private void BuildBeach()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Beach);
            const string g = "BaiTiTop";
            MapPoint dir = lm.Center.Normalized;
            MapPoint side = new MapPoint(dir.z, -dir.x);
            for (int i = 0; i < 3; i++)
            {
                MapPoint p = _f.CoastPoint(dir, 6f + i * 4f) + side * (-20f + i * 18f);
                Add("gen:Props/Boat_ThuyenNan", g, p, _s.waterLevel - 0.1f, MapMath.YawOf(side) + Rand(-30, 30), 1f, PlacementCollider.Mesh, PlacementLod.Prop);
            }
            for (int i = 0; i < 3; i++)
            {
                MapPoint p = _f.CoastPoint(dir, -9f) + side * (-12f + i * 11f);
                AddOnGround("gen:Props/Boat_ThuyenThung", g, p, Rand(0, 360), 1f, PlacementCollider.Mesh, PlacementLod.Prop, 0.1f);
            }
            MapPoint hut = _f.CoastPoint(dir, -24f) + side * 14f;
            AddBuilding("gen:Architecture/Pavilion_Dinh", g, hut, MapMath.YawOf(dir), 4.2f, 0.9f);
            PickupSpots.Add(Spot(_f.CoastPoint(dir, -15f)));
        }

        private void BuildSeaRocks()
        {
            foreach (ResolvedLandmark lm in Landmarks)
            {
                if (lm.Kind != LandmarkKind.SeaRocks) continue;
                MapPoint dir = lm.Center.Normalized;
                MapPoint side = new MapPoint(dir.z, -dir.x);
                bool cocks = lm.Id == "hon_ga_choi";
                // Two rocks leaning towards each other: Gà Chọi (fighting cocks) taller, Trống Mái smaller.
                MapPoint a = lm.Center + side * (cocks ? 7f : 5f);
                MapPoint b = lm.Center - side * (cocks ? 7f : 5f);
                string asset = cocks ? "gen:Nature/Karst_Tower_C" : "gen:Nature/Karst_Islet";
                Add(asset, lm.Id, a, _s.waterLevel - _s.wadeDepth, MapMath.YawOf(side), cocks ? 0.55f : 1.6f, PlacementCollider.Mesh, PlacementLod.None, 0.05f);
                Add(asset, lm.Id, b, _s.waterLevel - _s.wadeDepth, MapMath.YawOf(side) + 180f, cocks ? 0.48f : 1.25f, PlacementCollider.Mesh, PlacementLod.None, 0.05f);
                Keepouts.Add((lm.Center, 14f));
            }
        }

        private void BuildPineHill()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.PineHill);
            const string g = "DoiThong";
            foreach (MapPoint p in JitteredGrid(lm.Center, lm.Radius, 11f))
            {
                if (_rng.NextDouble() < 0.25 || !FreeGround(p, 32f, 3.5f, 1.4f)) continue;
                AddOnGround("kit:Pine_" + (1 + _rng.Next(5)), g, p, Rand(0, 360), Rand(1.1f, 1.7f), PlacementCollider.Trunk, PlacementLod.Tree, 0.2f);
                Keepouts.Add((p, 1.8f));
            }
            BotSpots.Add(Spot(lm.Center + new MapPoint(6f, 6f)));
        }

        /// <summary>Miếu Sơn Thần: a small mountain-spirit shrine on the west hill (pavilion, drum, jars, old tree).</summary>
        private void BuildShrine()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Shrine);
            MapPoint c = lm.Center;
            const string g = "MieuSonThan";
            AddBuilding("gen:Architecture/Pavilion_Dinh", g, c, 160f, 3.6f, 0.8f);
            float y = Placements[Placements.Count - 1].Y;
            Add("gen:Props/Prop_TrongDong", g, c, y + 0.35f, 10f, 0.8f);
            foreach (var off in new[] { new MapPoint(4.2f, 2.5f), new MapPoint(-4.4f, 2.2f) })
                Add("gen:Props/Prop_Chum", g, c + off, H(c + off) - 0.03f, Rand(0, 360), 1f, PlacementCollider.Mesh, PlacementLod.Prop);
            MapPoint tree = c + new MapPoint(-7f, -6f);
            AddOnGround("kit:TwistedTree_2", g, tree, 70f, 1.8f, PlacementCollider.Trunk, PlacementLod.Tree, 0.2f);
            Keepouts.Add((tree, 2.5f));
            PickupSpots.Add(Spot(c + new MapPoint(0f, -6f)));
        }

        private void BuildBridges()
        {
            foreach (LineSpec path in _s.paths)
            foreach (LineSpec stream in _s.streams)
            for (int i = 0; i < path.points.Length - 1; i++)
            for (int j = 0; j < stream.points.Length - 1; j++)
            {
                if (!MapMath.SegmentIntersection(path.points[i], path.points[i + 1], stream.points[j], stream.points[j + 1], out MapPoint hit))
                    continue;
                MapPoint dir = (path.points[i + 1] - path.points[i]).Normalized;
                MapPoint e1 = hit + dir * 8f, e2 = hit - dir * 8f;
                float y = Math.Min(H(e1), H(e2)) - 0.12f;
                // bridge model spans local x
                Add("gen:Architecture/Bridge_CauGo", "Bridges", hit, Math.Max(y, _s.waterLevel + 0.2f), MapMath.YawOf(dir) - 90f);
                Keepouts.Add((hit, 9f));
            }
        }

        private void BuildSeaKarsts()
        {
            string[] towers = { "Karst_Tower_A", "Karst_Tower_B", "Karst_Tower_C", "Karst_Islet" };
            float b = _s.BoundaryRadius;
            // Scenery ring outside the play boundary (towers rise out of the deep bay).
            for (int i = 0; i < 46; i++)
            {
                float a = i / 46f * 2f * (float)Math.PI + Rand(-0.05f, 0.05f);
                float r = Rand(b + 35f, _s.halfSize + 220f);
                var p = new MapPoint((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                Add("gen:Nature/" + towers[i % 4], "KarstsSea", p, _s.waterLevel - _s.deepDepth, Rand(0, 360),
                    Rand(0.8f, 1.7f), PlacementCollider.None, PlacementLod.None, 0.03f);
            }
            // Reachable islets in the shallows (wade out, climb with khinh công).
            int placed = 0;
            for (int tries = 0; placed < 7 && tries < 200; tries++)
            {
                float a = Rand(0f, 2f * (float)Math.PI);
                var dir = new MapPoint((float)Math.Cos(a), (float)Math.Sin(a));
                MapPoint p = _f.CoastPoint(dir, Rand(20f, 40f));
                if (MapPoint.Distance(p, new MapPoint(0, 0)) > b - 12f || InKeepout(p, 25f)) continue;
                bool nearLandmark = false;
                foreach (var lm in Landmarks) if (MapPoint.Distance(p, lm.Center) < lm.Radius + 20f) nearLandmark = true;
                if (nearLandmark) continue;
                Add("gen:Nature/" + (placed % 2 == 0 ? "Karst_Islet" : "Karst_Tower_C"), "KarstsShallow", p,
                    _s.waterLevel - _s.wadeDepth, Rand(0, 360), placed % 2 == 0 ? Rand(1.0f, 1.6f) : Rand(0.4f, 0.6f),
                    PlacementCollider.Mesh, PlacementLod.None, 0.05f);
                Keepouts.Add((p, 12f));
                placed++;
            }
        }

        // ================================================================== scatter

        private static readonly string[] BambooClumps = { "Bamboo_Clump_A", "Bamboo_Clump_B", "Bamboo_Clump_C" };

        private void ScatterBambooForest()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.BambooForest);
            float spacing = 12.5f / (float)Math.Sqrt(Math.Max(0.1f, _s.foliageDensity));
            int k = 0;
            foreach (MapPoint p in JitteredGrid(lm.Center, lm.Radius, spacing))
            {
                float edge = MapPoint.Distance(p, lm.Center) / lm.Radius;
                if (_rng.NextDouble() < edge * edge * 0.8f) continue;
                if (!FreeGround(p, 30f, 3.5f)) continue;
                AddOnGround("gen:Nature/" + BambooClumps[k++ % 3], "RungTre", p, Rand(0, 360), Rand(0.85f, 1.25f),
                            PlacementCollider.Trunk, PlacementLod.Bamboo, 0.15f);
                Keepouts.Add((p, 1.6f));
            }
        }

        /// <summary>Lũy tre làng: a bamboo hedge ring around the village, open where roads pass.</summary>
        private void ScatterVillageHedge()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.Village);
            int k = 0;
            for (float deg = 0f; deg < 360f; deg += 6.5f)
            {
                float a = (deg + Rand(-1.5f, 1.5f)) * MapMath.Deg2Rad;
                float r = 73f + Rand(-3f, 3f);
                var p = new MapPoint(lm.Center.x + (float)Math.Cos(a) * r, lm.Center.z + (float)Math.Sin(a) * r);
                if (!FreeGround(p, 30f, 7f)) continue;
                AddOnGround("gen:Nature/" + BambooClumps[k++ % 3], "LuyTre", p, Rand(0, 360), Rand(0.8f, 1.1f),
                            PlacementCollider.Trunk, PlacementLod.Bamboo, 0.15f);
                Keepouts.Add((p, 1.6f));
            }
        }

        private void ScatterRice()
        {
            ResolvedLandmark lm = Landmark(LandmarkKind.RiceTerraces);
            const float scale = 0.6f;                    // 8 m model -> 4.8 m patches fit one terrace step
            foreach (MapPoint p in JitteredGrid(lm.Center, lm.Radius, 5f))
            {
                if (!_f.InTerraces(p, 3f)) continue;
                if (_f.SlopeDegrees(p.x, p.z) > 8f || _f.DistanceToPaths(p) < 3f || InKeepout(p, 0f)) continue;
                // keep patches on a single terrace step: all four corners within 0.3 m
                float h = H(p);
                bool flat = true;
                for (int c = 0; c < 4 && flat; c++)
                {
                    float a = c * (float)Math.PI / 2f + 0.785f;
                    MapPoint q = new MapPoint(p.x + (float)Math.Cos(a) * 3.4f, p.z + (float)Math.Sin(a) * 3.4f);
                    flat = Math.Abs(H(q) - h) < 0.3f;
                }
                if (!flat) continue;
                Add("gen:Nature/Rice_Patch", "RuongLua", p, h - 0.02f, Rand(-6f, 6f), scale, PlacementCollider.None, PlacementLod.Rice);
            }
        }

        private void ScatterTreesAndRocks()
        {
            float d = Math.Max(0.1f, _s.foliageDensity);
            string[] broadleaf = { "CommonTree_1", "CommonTree_2", "CommonTree_4", "CommonTree_5", "TwistedTree_1", "TwistedTree_3" };
            var origin = new MapPoint(0f, 0f);
            foreach (MapPoint p in JitteredGrid(origin, _s.BoundaryRadius, 24f / (float)Math.Sqrt(d)))
            {
                if (_rng.NextDouble() > 0.42) continue;
                if (_f.InTerraces(p, -6f) || _f.LandmarkWeight(p, LandmarkKind.BambooForest) > 0.2f) continue;
                if (!FreeGround(p, 33f, 4f, 1.4f)) continue;
                float h = H(p);
                string tree = h > 22f ? "Pine_" + (1 + _rng.Next(5)) : broadleaf[_rng.Next(broadleaf.Length)];
                AddOnGround("kit:" + tree, "Cay", p, Rand(0, 360), Rand(1.0f, 1.6f), PlacementCollider.Trunk, PlacementLod.Tree, 0.2f);
                Keepouts.Add((p, 1.8f));
            }
            foreach (MapPoint p in JitteredGrid(origin, _s.BoundaryRadius, 30f / (float)Math.Sqrt(d)))
            {
                if (_rng.NextDouble() > 0.5) continue;
                if (!FreeGround(p, 45f, 3f, 0.3f)) continue;
                AddOnGround("kit:Rock_Medium_" + (1 + _rng.Next(3)), "Da", p, Rand(0, 360), Rand(0.8f, 2.2f), PlacementCollider.Mesh, PlacementLod.Shrub, 0.25f);
                Keepouts.Add((p, 1.5f));
            }
            foreach (MapPoint p in JitteredGrid(origin, _s.BoundaryRadius, 20f / (float)Math.Sqrt(d)))
            {
                if (_rng.NextDouble() > 0.45) continue;
                if (_f.InTerraces(p, -4f) || !FreeGround(p, 30f, 2.5f, 1.0f)) continue;
                string bush = _rng.NextDouble() < 0.7 ? "Bush_Common" : "Bush_Common_Flowers";
                AddOnGround("kit:" + bush, "BuiCay", p, Rand(0, 360), Rand(0.9f, 1.5f), PlacementCollider.None, PlacementLod.Shrub, 0.1f);
            }
        }

        /// <summary>Grass, flowers and ferns: dense around landmarks and roads, sparse elsewhere. No collision.</summary>
        private void ScatterGroundCover()
        {
            float d = Math.Max(0.1f, _s.foliageDensity);
            string[] cover = { "Grass_Common_Short", "Grass_Common_Short", "Grass_Wispy_Tall", "Grass_Common_Tall",
                               "Flower_3_Group", "Flower_4_Group", "Fern_1", "Plant_1" };
            var origin = new MapPoint(0f, 0f);
            foreach (MapPoint p in JitteredGrid(origin, _s.BoundaryRadius, 9f / (float)Math.Sqrt(d)))
            {
                float pathD = _f.DistanceToPaths(p);
                bool nearRoad = pathD < 14f;
                bool nearLandmark = false;
                foreach (var lm in Landmarks)
                    if (lm.Kind != LandmarkKind.SeaRocks && MapPoint.Distance(p, lm.Center) < lm.Radius * 0.8f) { nearLandmark = true; break; }
                double keep = nearRoad || nearLandmark ? 0.55 : 0.16;
                if (_rng.NextDouble() > keep) continue;
                if (_f.InTerraces(p) || pathD < 0.8f) continue;
                if (!FreeGround(p, 35f, 0.8f, 0.9f)) continue;
                string asset = cover[_rng.Next(cover.Length)];
                bool flower = asset.StartsWith("Flower");
                AddOnGround("kit:" + asset, "Co", p, Rand(0, 360), flower ? Rand(0.4f, 0.55f) : Rand(0.9f, 1.4f),
                            PlacementCollider.None, PlacementLod.Grass, 0.05f);
            }
        }

        // ================================================================== spawns

        /// <summary>Battle-royale spawn points: on dry, gentle ground, away from buildings, spread by farthest-point
        /// sampling (first one at the player start).</summary>
        private void PickSpawns()
        {
            var candidates = new List<MapPoint>();
            for (float z = -_s.BoundaryRadius; z <= _s.BoundaryRadius; z += 20f)
            for (float x = -_s.BoundaryRadius; x <= _s.BoundaryRadius; x += 20f)
            {
                var p = new MapPoint(x, z);
                if (!FreeGround(p, 18f, 0f, 1.5f) || InKeepout(p, 4f)) continue;
                candidates.Add(p);
            }
            var chosen = new List<MapPoint> { PlayerStart.Point };
            while (chosen.Count < _s.spawnPointCount && candidates.Count > 0)
            {
                int best = -1;
                float bestD = -1f;
                for (int i = 0; i < candidates.Count; i++)
                {
                    float dmin = float.MaxValue;
                    foreach (MapPoint c in chosen) dmin = Math.Min(dmin, MapPoint.Distance(c, candidates[i]));
                    if (dmin > bestD) { bestD = dmin; best = i; }
                }
                if (best < 0 || bestD < _s.spawnMinSpacing) break;
                chosen.Add(candidates[best]);
                candidates.RemoveAt(best);
            }
            foreach (MapPoint p in chosen)
                Spawns.Add(new SpawnPoint { X = p.x, Y = H(p) + 0.1f, Z = p.z, Yaw = MapMath.YawOf(new MapPoint(-p.x, -p.z)) });
        }
    }
}
