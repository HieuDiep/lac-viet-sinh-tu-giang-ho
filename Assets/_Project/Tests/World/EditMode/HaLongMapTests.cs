using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LacViet.World;
using NUnit.Framework;

namespace LacViet.Tests
{
    /// <summary>
    /// M3 map rules on the pure map logic (no scene): size, sea and boundary, watertight terrain, flat village,
    /// streams reaching the sea, buildings and spawns placed sensibly, landmarks. TC-M3-01..16 in TEST_PLAN.
    /// </summary>
    public sealed class HaLongMapTests
    {
        private static HaLongMapSettings _s;
        private static HaLongHeightField _f;
        private static HaLongLayout _layout;

        [OneTimeSetUp]
        public void Setup()
        {
            _s = HaLongMapSettings.CreateDefault();
            _f = new HaLongHeightField(_s);
            _layout = HaLongLayout.Generate(_f);
        }

        private static bool IsWaterAsset(string asset) =>
            asset.Contains("NhaSanChai") || asset.Contains("Pier_") || asset.Contains("Boat_") ||
            asset.Contains("Pagoda_") || asset.Contains("Karst_") || asset.Contains("Bridge_");

        [Test] // TC-M3-01
        public void DefaultSettings_AreValid()
        {
            CollectionAssert.IsEmpty(_s.Validate());
        }

        [Test] // TC-M3-02
        public void Generation_IsDeterministic()
        {
            var f2 = new HaLongHeightField(HaLongMapSettings.CreateDefault());
            for (int i = 0; i < 200; i++)
            {
                float x = -600f + i * 6.1f, z = 500f - i * 5.3f;
                Assert.AreEqual(_f.Height(x, z), f2.Height(x, z), 0f, $"height at {x},{z}");
            }
            HaLongLayout l2 = HaLongLayout.Generate(f2);
            Assert.AreEqual(_layout.Placements.Count, l2.Placements.Count);
            for (int i = 0; i < _layout.Placements.Count; i += 37)
                Assert.AreEqual(_layout.Placements[i].ToString(), l2.Placements[i].ToString());
        }

        [Test] // TC-M3-03 "bản đồ rộng": at least ~850 m of land across in both directions
        public void Island_IsWideEnoughToExplore()
        {
            Assert.That(LandSpan(true), Is.GreaterThan(850f));
            Assert.That(LandSpan(false), Is.GreaterThan(850f));
        }

        private static float LandSpan(bool alongX)
        {
            float min = float.MaxValue, max = float.MinValue;
            for (float t = -_s.halfSize; t <= _s.halfSize; t += 2f)
            {
                float x = alongX ? t : 0f, z = alongX ? 0f : t;
                if (_f.Height(x, z) > _s.waterLevel) { min = Math.Min(min, t); max = Math.Max(max, t); }
            }
            return max - min;
        }

        [Test] // TC-M3-04 the play boundary lies in shallow water, beyond it the bay deepens; terrain covers past it
        public void Boundary_IsInWater_AndInsideTerrain()
        {
            float r = _s.BoundaryRadius;
            Assert.That(r + 60f, Is.LessThan(_s.halfSize), "terrain must extend past the boundary");
            for (int k = 0; k < 360; k += 3)
            {
                float a = k * MapMath.Deg2Rad;
                float x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r;
                float h = _f.Height(x, z);
                Assert.That(h, Is.LessThan(_s.waterLevel - 0.5f), $"boundary at {k}° must be in the sea");
                Assert.That(h, Is.GreaterThanOrEqualTo(_s.waterLevel - _s.wadeDepth - 0.01f), $"boundary at {k}° must stay wadeable");
                float outer = _f.Height(x * 1.15f, z * 1.15f);
                Assert.That(outer, Is.LessThan(h), "the bay deepens outside the boundary");
            }
        }

        [Test] // TC-M3-05 no holes: neighbouring chunks share their edge heights exactly, no flipped/degenerate faces
        public void TerrainChunks_AreWatertight_AndFaceUp()
        {
            var b = new TerrainChunkBuilder(_f);
            int n = _s.ChunksPerSide;
            var c00 = b.Build(4, 4);
            var c10 = b.Build(5, 4);
            var c01 = b.Build(4, 5);
            AssertSharedEdge(c00, c10, true);
            AssertSharedEdge(c00, c01, false);
            foreach (var c in new[] { c00, c10, c01, b.Build(0, 0), b.Build(n - 1, n - 1) })
            {
                Assert.AreEqual(_s.chunkCells * _s.chunkCells * 2, c.TriangleCount);
                for (int v = 0; v < c.VertexCount; v++)
                    Assert.That(c.Normals[v * 3 + 1], Is.GreaterThan(0.05f), "every terrain face must point up");
                for (int t = 0; t < c.TriangleCount; t++)
                {
                    // clockwise from above (Unity front face): cross((b-a),(c-a)).y > 0
                    int i = t * 9;
                    float ax = c.Positions[i], az = c.Positions[i + 2];
                    float bx = c.Positions[i + 3], bz = c.Positions[i + 5];
                    float cx = c.Positions[i + 6], cz = c.Positions[i + 8];
                    float crossY = (bz - az) * (cx - ax) - (bx - ax) * (cz - az);
                    Assert.That(crossY, Is.GreaterThan(0f), $"triangle {t} winding");
                }
            }
        }

        private void AssertSharedEdge(TerrainChunkData a, TerrainChunkData b, bool alongX)
        {
            float size = _s.chunkCells * _s.cellSize;
            var aEdge = new Dictionary<int, float>();
            var bEdge = new Dictionary<int, float>();
            for (int v = 0; v < a.VertexCount; v++)
            {
                float lx = a.Positions[v * 3], lz = a.Positions[v * 3 + 2];
                if (Math.Abs((alongX ? lx : lz) - size) < 1e-3f)
                    aEdge[(int)Math.Round(alongX ? lz : lx)] = a.Positions[v * 3 + 1];
            }
            for (int v = 0; v < b.VertexCount; v++)
            {
                float lx = b.Positions[v * 3], lz = b.Positions[v * 3 + 2];
                if (Math.Abs(alongX ? lx : lz) < 1e-3f)
                    bEdge[(int)Math.Round(alongX ? lz : lx)] = b.Positions[v * 3 + 1];
            }
            Assert.AreEqual(_s.chunkCells + 1, aEdge.Count);
            foreach (var kv in aEdge)
                Assert.AreEqual(kv.Value, bEdge[kv.Key], 0f, $"seam height mismatch at {kv.Key}");
        }

        [Test] // TC-M3-06 mobile budget for the terrain
        public void Terrain_TriangleBudget()
        {
            int total = _s.ChunksPerSide * _s.ChunksPerSide * _s.chunkCells * _s.chunkCells * 2;
            Assert.That(total, Is.LessThanOrEqualTo(220000));
            Assert.That(_s.chunkCells * _s.chunkCells * 2 * 3, Is.LessThan(65000), "16-bit index buffer per chunk");
        }

        [Test] // TC-M3-07 village plateau is flat where the houses stand
        public void Village_IsFlat_UnderBuildings()
        {
            foreach (Placement p in _layout.Placements.Where(p => p.Group == "LangCo" && p.Asset.Contains("Architecture")))
                Assert.That(_f.SlopeDegrees(p.X, p.Z), Is.LessThan(6f), p.ToString());
        }

        [Test] // TC-M3-08 streams and the pond hold water and the stream reaches the sea
        public void Stream_And_Pond_AreBelowWater()
        {
            LineSpec stream = _s.streams[0];
            for (int i = 0; i < stream.points.Length - 1; i++)
            for (float t = 0f; t <= 1f; t += 0.1f)
            {
                MapPoint a = stream.points[i], b = stream.points[i + 1];
                var p = new MapPoint(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t);
                Assert.That(_f.Height(p.x, p.z), Is.LessThan(_s.waterLevel - 0.3f), $"stream bed at {p}");
            }
            MapPoint last = stream.points[stream.points.Length - 1];
            Assert.That(_f.Inland(last.x, last.z), Is.LessThan(0f), "stream must end in the sea");
            PondSpec pond = _s.ponds[0];
            Assert.That(_f.Height(pond.center.x, pond.center.z), Is.LessThan(_s.waterLevel - 0.5f));
        }

        [Test] // TC-M3-09 land buildings stand on dry ground, inside the boundary
        public void Buildings_OnDryLand_InsideBoundary()
        {
            foreach (Placement p in _layout.Placements)
            {
                bool seaScenery = p.Group == "KarstsSea";
                if (!seaScenery)
                    Assert.IsTrue(_f.InsideBoundary(p.X, p.Z), $"outside boundary: {p}");
                if (IsWaterAsset(p.Asset) || seaScenery) continue;
                Assert.That(_f.Height(p.X, p.Z), Is.GreaterThan(_s.waterLevel), $"under water: {p}");
            }
        }

        [Test] // TC-M3-10 buildings don't overlap each other
        public void Buildings_DoNotOverlap()
        {
            var houses = _layout.Placements.Where(p => p.Asset.Contains("Architecture/") && !p.Asset.Contains("Pier_")).ToList();
            Assert.That(houses.Count, Is.GreaterThanOrEqualTo(15));
            for (int i = 0; i < houses.Count; i++)
            for (int j = i + 1; j < houses.Count; j++)
                Assert.That(MapPoint.Distance(houses[i].Point, houses[j].Point), Is.GreaterThan(8f),
                    $"{houses[i]} vs {houses[j]}");
        }

        [Test] // TC-M3-11 roads stay clear: no tree, bamboo or rock on a path
        public void Paths_AreClearOfObstacles()
        {
            foreach (Placement p in _layout.Placements)
            {
                if (p.Collider == PlacementCollider.None) continue;
                if (p.Asset.Contains("Bridge_") || p.Asset.Contains("Pier_") || p.Asset.Contains("Karst_Arch") || p.Asset.Contains("Gate_")) continue;
                if (p.Group == "KarstsSea") continue;
                Assert.That(_f.DistanceToPaths(p.Point), Is.GreaterThan(1.0f), $"blocks a path: {p}");
            }
        }

        [Test] // TC-M3-12 bridges where roads cross the stream
        public void Bridges_AtEveryRoadStreamCrossing()
        {
            var bridges = _layout.Placements.Where(p => p.Asset.Contains("Bridge_")).ToList();
            Assert.That(bridges.Count, Is.GreaterThanOrEqualTo(2));
            foreach (Placement b in bridges)
            {
                Assert.That(_f.DistanceToStreams(b.Point), Is.LessThan(0f), "bridge spans the stream");
                Assert.That(b.Y, Is.GreaterThan(_s.waterLevel), "deck above the water");
            }
        }

        [Test] // TC-M3-13 battle-royale spawns: 16, dry, gentle, spread out
        public void Spawns_AreDry_Gentle_AndSpread()
        {
            Assert.AreEqual(_s.spawnPointCount, _layout.Spawns.Count);
            for (int i = 0; i < _layout.Spawns.Count; i++)
            {
                SpawnPoint a = _layout.Spawns[i];
                Assert.That(_f.Height(a.X, a.Z), Is.GreaterThan(_s.waterLevel + 1f));
                if (i > 0) Assert.That(_f.SlopeDegrees(a.X, a.Z), Is.LessThan(20f));
                for (int j = i + 1; j < _layout.Spawns.Count; j++)
                    Assert.That(MapPoint.Distance(a.Point, _layout.Spawns[j].Point), Is.GreaterThanOrEqualTo(_s.spawnMinSpacing));
            }
            Assert.That(_f.Height(_layout.PlayerStart.X, _layout.PlayerStart.Z), Is.GreaterThan(_s.waterLevel + 1f));
        }

        [Test] // TC-M3-14 "nhiều địa danh": 12 named landmarks, land ones on land, sea ones in reachable water
        public void Landmarks_AreNamed_AndPlaced()
        {
            Assert.That(_layout.Landmarks.Count, Is.GreaterThanOrEqualTo(12));
            Assert.AreEqual(_layout.Landmarks.Count, _layout.Landmarks.Select(l => l.Id).Distinct().Count());
            foreach (ResolvedLandmark l in _layout.Landmarks)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(l.DisplayName));
                Assert.IsTrue(_f.InsideBoundary(l.Center.x, l.Center.z), l.Id);
                bool water = l.Kind == LandmarkKind.SeaRocks || l.Kind == LandmarkKind.FishingVillage;
                if (l.Kind == LandmarkKind.Pagoda)      // centre is the lotus pond, the courtyard around it is dry
                    Assert.That(_f.Height(l.Center.x + 20f, l.Center.z), Is.GreaterThan(_s.waterLevel), l.Id);
                else if (water) Assert.That(_f.Height(l.Center.x, l.Center.z), Is.LessThan(_s.waterLevel), l.Id);
                else if (l.Kind != LandmarkKind.Beach)
                    Assert.That(_f.Height(l.Center.x, l.Center.z), Is.GreaterThan(_s.waterLevel), l.Id);
                Assert.IsTrue(_layout.Placements.Any(p => MapPoint.Distance(p.Point, l.Center) < l.Radius),
                    $"landmark {l.Id} has nothing in it");
            }
            Assert.That(_layout.Placements.Count(p => p.Asset.Contains("Rice_")), Is.GreaterThan(80), "rice terraces planted");
            Assert.That(_layout.Placements.Count(p => p.Group == "RungTre"), Is.GreaterThan(60), "bamboo forest");
            Assert.That(_layout.Placements.Count(p => p.Asset.Contains("NhaSanChai")), Is.GreaterThanOrEqualTo(6), "floating village");
        }

        [Test] // TC-M3-15 roads are walkable (slope below the 45° character limit, dry except at bridges)
        public void Roads_AreWalkable()
        {
            foreach (LineSpec path in _s.paths)
            for (int i = 0; i < path.points.Length - 1; i++)
            for (float t = 0f; t <= 1f; t += 0.02f)
            {
                MapPoint a = path.points[i], b = path.points[i + 1];
                var p = new MapPoint(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t);
                if (_f.DistanceToStreams(p) < 9f) continue;   // bridge
                Assert.That(_f.SlopeDegrees(p.x, p.z), Is.LessThan(38f), $"{path.name} too steep at {p}");
                if (_f.Inland(p.x, p.z) > 0f)
                    Assert.That(_f.Height(p.x, p.z), Is.GreaterThan(_s.waterLevel - 0.35f), $"{path.name} flooded at {p}");
            }
        }

        [Test] // TC-M3-16 palette UVs in C# match the art generator's swatch order
        public void PaletteSwatches_MatchArtGenerator()
        {
            string root = Environment.GetEnvironmentVariable("LACVIET_ROOT") ?? Directory.GetCurrentDirectory();
            string py = Path.Combine(root, "Tools", "artgen", "palette.py");
            if (!File.Exists(py)) Assert.Ignore("palette.py not found from " + root);
            var names = new List<string>();
            bool inList = false;
            foreach (string line in File.ReadAllLines(py))
            {
                if (line.StartsWith("SWATCHES")) { inList = true; continue; }
                if (!inList) continue;
                if (line.StartsWith("]")) break;
                int idx = 0;
                while ((idx = line.IndexOf("(\"", idx, StringComparison.Ordinal)) >= 0)
                {
                    int end = line.IndexOf('"', idx + 2);
                    names.Add(line.Substring(idx + 2, end - idx - 2));
                    idx = end;
                }
            }
            CollectionAssert.AreEqual(names, PaletteSwatch.Names);
        }
    }

    public sealed class LandmarkTrackerTests
    {
        private static ResolvedLandmark L(string id, float x, float z, float r) =>
            new ResolvedLandmark { Id = id, DisplayName = id, Center = new MapPoint(x, z), Radius = r };

        [Test]
        public void Enter_Once_ThenNoRepeatUntilLeft()
        {
            var t = new LandmarkTracker(new[] { L("a", 0, 0, 50) });
            Assert.AreEqual(-1, t.Update(new MapPoint(100, 0)));
            Assert.AreEqual(0, t.Update(new MapPoint(40, 0)));
            Assert.AreEqual(-1, t.Update(new MapPoint(10, 0)));
            Assert.AreEqual(-1, t.Update(new MapPoint(55, 0)), "hysteresis: still inside at 1.1 r");
            Assert.AreEqual(-1, t.Update(new MapPoint(60, 0)), "left at > 1.15 r");
            Assert.AreEqual(0, t.Update(new MapPoint(45, 0)), "re-entering shows the name again");
            Assert.IsTrue(t.HasVisited("a"));
        }

        [Test]
        public void NestedSmallerLandmark_Wins()
        {
            var t = new LandmarkTracker(new[] { L("big", 0, 0, 100), L("small", 20, 0, 15) });
            Assert.AreEqual(0, t.Update(new MapPoint(-50, 0)));
            Assert.AreEqual(1, t.Update(new MapPoint(22, 0)));
            Assert.AreEqual(2, t.VisitedCount);
        }

        [Test]
        public void Overlapping_PicksSmallest()
        {
            var t = new LandmarkTracker(new[] { L("big", 0, 0, 100), L("small", 0, 0, 30) });
            Assert.AreEqual(1, t.Update(new MapPoint(5, 5)));
        }
    }
}
