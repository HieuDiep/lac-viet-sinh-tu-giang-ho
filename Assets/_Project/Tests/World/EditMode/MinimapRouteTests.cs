using System.Collections.Generic;
using LacViet.World;
using NUnit.Framework;

namespace LacViet.Tests
{
    /// <summary>
    /// T-091..T-093 on the pure map logic: map frame maths, baked map picture, road graph and route guidance,
    /// open ground for match objects. TC-MAP-01..12 in TEST_PLAN.
    /// </summary>
    public sealed class MinimapRouteTests
    {
        private static HaLongMapSettings _s;
        private static HaLongHeightField _f;
        private static HaLongLayout _layout;
        private static RouteGraph _graph;

        [OneTimeSetUp]
        public void Setup()
        {
            _s = HaLongMapSettings.CreateDefault();
            _f = new HaLongHeightField(_s);
            _layout = HaLongLayout.Generate(_f);
            _graph = new RouteGraph(_s, _layout.Landmarks);
        }

        private static MapPoint Lm(string id) => _layout.Landmarks.Find(l => l.Id == id).Center;

        [Test] // TC-MAP-01
        public void MapFrame_RoundTripsAndCoversBoundary()
        {
            MapFrame frame = MapFrame.ForMap(_s);
            Assert.GreaterOrEqual(frame.halfExtent, _s.BoundaryRadius);
            var p = new MapPoint(123f, -321f);
            MapPoint back = frame.ToWorld(frame.ToUv(p));
            Assert.AreEqual(p.x, back.x, 1e-3f);
            Assert.AreEqual(p.z, back.z, 1e-3f);
            MapPoint sw = frame.ToUv(new MapPoint(-frame.halfExtent, -frame.halfExtent));
            Assert.AreEqual(0f, sw.x, 1e-5f);
            Assert.AreEqual(0f, sw.z, 1e-5f);
        }

        [Test] // TC-MAP-02
        public void ToView_PinsFarPointsToTheEdge()
        {
            var viewer = new MapPoint(10f, 10f);
            Assert.IsTrue(MapFrame.ToView(new MapPoint(60f, 10f), viewer, 100f, 0.95f, out MapPoint near));
            Assert.AreEqual(0.5f, near.x, 1e-4f);
            Assert.IsFalse(MapFrame.ToView(new MapPoint(10f, 510f), viewer, 100f, 0.95f, out MapPoint far));
            Assert.AreEqual(0f, far.x, 1e-4f);
            Assert.AreEqual(0.95f, far.z, 1e-4f);
        }

        [Test] // TC-MAP-03
        public void Bake_PaintsSeaAroundAndLandInTheMiddle()
        {
            MapFrame frame = MapFrame.ForMap(_s);
            const int size = 96;
            byte[] px = MinimapBaker.Bake(_f, frame, size, MinimapBaker.Roofs(_layout));
            Assert.AreEqual(size * size * 4, px.Length);
            // Corner is sea: blue dominates red. Village (land) is not.
            Assert.Greater(px[2], px[0], "corner should be sea");
            MapPoint uv = frame.ToUv(Lm("lang_co"));
            int o = ((int)(uv.z * size) * size + (int)(uv.x * size)) * 4;
            Assert.Greater(px[o] + px[o + 1], 2 * px[o + 2], "village should be land colour");
            for (int i = 3; i < px.Length; i += 4) Assert.AreEqual(255, px[i]);
        }

        [Test] // TC-MAP-04
        public void Roofs_AreBuildingsOnly()
        {
            var roofs = MinimapBaker.Roofs(_layout);
            Assert.That(roofs.Count, Is.InRange(8, 80));
            foreach (var r in roofs) Assert.That(r.radius, Is.InRange(4.1f, 7f));
        }

        [Test] // TC-MAP-05
        public void Graph_IsConnectedAcrossTheIsland()
        {
            Assert.That(_graph.NodeCount, Is.GreaterThan(60));
            // Road network + landmark hubs form one connected graph: flood fill from node 0 reaches every node.
            var seen = new HashSet<int> { 0 };
            var stack = new Stack<int>();
            stack.Push(0);
            while (stack.Count > 0)
                foreach (int v in _graph.NeighboursOf(stack.Pop()))
                    if (seen.Add(v)) stack.Push(v);
            Assert.AreEqual(_graph.NodeCount, seen.Count, "road graph should be one connected network");
        }

        [Test] // TC-MAP-06
        public void Route_FromVillageToTiTopBeach_FollowsRoads()
        {
            var route = new List<MapPoint>();
            MapPoint from = new MapPoint(_layout.PlayerStart.X, _layout.PlayerStart.Z);
            MapPoint to = Lm("bai_ti_top");
            float len = _graph.FindRoute(from, to, route);
            float straight = MapPoint.Distance(from, to);
            Assert.That(route.Count, Is.GreaterThan(5), "route should use road nodes");
            Assert.AreEqual(from.x, route[0].x, 1e-3f);
            Assert.AreEqual(to.z, route[route.Count - 1].z, 1e-3f);
            Assert.That(len, Is.GreaterThanOrEqualTo(straight - 0.01f));
            Assert.That(len, Is.LessThan(straight * _graph.OffroadPenalty), "never worse than walking straight");
            // Most of the route lies on roads.
            int onRoad = 0;
            for (int i = 1; i < route.Count - 1; i++) if (_f.DistanceToPaths(route[i]) < 1f) onRoad++;
            Assert.That(onRoad, Is.GreaterThan((route.Count - 2) / 2));
            TestContext.WriteLine($"route village → Ti Tốp: {route.Count} points, {len:F0} m (straight {straight:F0} m)");
        }

        [Test] // TC-MAP-07
        public void Route_ReachesEveryLandmark()
        {
            var route = new List<MapPoint>();
            MapPoint from = new MapPoint(_layout.PlayerStart.X, _layout.PlayerStart.Z);
            foreach (var lm in _layout.Landmarks)
            {
                float len = _graph.FindRoute(from, lm.Center, route);
                Assert.That(route.Count, Is.GreaterThanOrEqualTo(2), lm.Id);
                Assert.That(len, Is.GreaterThan(0f), lm.Id);
                Assert.That(len, Is.LessThan(2000f), lm.Id);
            }
        }

        [Test] // TC-MAP-08
        public void Route_ToSelf_IsTwoPoints()
        {
            var route = new List<MapPoint>();
            var p = new MapPoint(5f, 5f);
            float len = _graph.FindRoute(p, p, route);
            Assert.AreEqual(2, route.Count);
            Assert.AreEqual(0f, len, 1e-3f);
        }

        [Test] // TC-MAP-09
        public void Guide_CountsDownAndArrives()
        {
            var guide = new RouteGuide(_graph);
            MapPoint start = new MapPoint(_layout.PlayerStart.X, _layout.PlayerStart.Z);
            MapPoint target = Lm("chua_lien_tri");
            guide.SetTarget("chua_lien_tri", target);
            guide.Update(0.1f, start);
            float first = guide.RemainingDistance;
            Assert.That(first, Is.GreaterThan(50f));
            Assert.IsFalse(guide.Arrived);

            // Walk along the route; the remaining distance must shrink and we must arrive.
            MapPoint pos = start;
            for (int step = 0; step < 4000 && !guide.Arrived; step++)
            {
                MapPoint dir = (guide.NextWaypoint - pos).Normalized;
                pos = pos + dir * 1.5f;
                guide.Update(0.25f, pos);
            }
            Assert.IsTrue(guide.Arrived, "following NextWaypoint should reach the target");
            Assert.AreEqual(0f, guide.RemainingDistance);
            Assert.That(guide.Replans, Is.GreaterThan(1));
        }

        [Test] // TC-MAP-10
        public void Guide_BearingPointsAtNextWaypoint()
        {
            var guide = new RouteGuide(_graph);
            var p = new MapPoint(0f, 0f);
            guide.SetTarget("east", new MapPoint(0f, 0f) + new MapPoint(40f, 0f));
            guide.Update(0.1f, p);
            float bearing = guide.BearingFrom(p);
            MapPoint d = guide.NextWaypoint - p;
            Assert.AreEqual(MapMath.YawOf(d), bearing, 1e-3f);
            guide.ClearTarget();
            Assert.IsFalse(guide.HasTarget);
            Assert.AreEqual(0, guide.Route.Count);
        }

        [Test] // TC-MAP-11
        public void OpenGround_IsDryGentleAndApart()
        {
            var finder = new OpenGroundFinder(_f, _layout.Keepouts);
            var spots = new List<MapPoint>();
            foreach (var lm in _layout.Landmarks)
            {
                if (lm.Kind == LandmarkKind.SeaRocks || lm.Kind == LandmarkKind.FishingVillage) continue;
                MapPoint p = finder.Find(lm.Center, 80f);
                spots.Add(p);
                Assert.Greater(_f.Height(p.x, p.z), _s.waterLevel + 0.7f, lm.Id);
                Assert.LessOrEqual(_f.SlopeDegrees(p.x, p.z), 16f, lm.Id);
                foreach (var k in _layout.Keepouts) Assert.GreaterOrEqual(MapPoint.Distance(p, k.center), k.radius, lm.Id);
            }
            for (int i = 0; i < spots.Count; i++)
            for (int j = i + 1; j < spots.Count; j++)
                Assert.Greater(MapPoint.Distance(spots[i], spots[j]), 8f);
        }

        [Test] // TC-MAP-12
        public void PlayArea_IsAtLeastTwentyTimesTheOldArena()
        {
            // Old Sinh Tử arena: 80 m × 80 m. Count dry land inside the play boundary on a 5 m grid.
            const float cell = 5f;
            int dry = 0;
            float r = _s.BoundaryRadius;
            for (float z = -r; z <= r; z += cell)
            for (float x = -r; x <= r; x += cell)
                if (_f.InsideBoundary(x, z) && !_f.IsUnderwater(x, z)) dry++;
            float land = dry * cell * cell;
            float ratio = land / (80f * 80f);
            TestContext.WriteLine($"dry land {land / 1e6f:F3} km², {ratio:F0}× the 80 m arena");
            Assert.That(ratio, Is.GreaterThanOrEqualTo(20f));
        }

        [Test] // TC-MAP-13
        public void SinhTuSites_AllPlacedOnDryGroundAndReachable()
        {
            SinhTuSites.Plan plan = SinhTuSites.Make(_layout, 4f);
            Assert.AreEqual(SinhTuSites.RivalLandmarks.Length, plan.Rivals.Count);
            Assert.AreEqual(SinhTuSites.Dens.Length, plan.Dens.Count);
            Assert.AreEqual(SinhTuSites.JarLandmarks.Length, plan.Jars.Count);
            var all = new List<MapPoint>();
            all.AddRange(plan.Rivals);
            all.AddRange(plan.Dens);
            all.AddRange(plan.Jars);
            all.Add(plan.Landing);
            MapPoint start = new MapPoint(_layout.PlayerStart.X, _layout.PlayerStart.Z);
            var route = new List<MapPoint>();
            foreach (MapPoint p in all)
            {
                Assert.Greater(_f.Height(p.x, p.z), _s.waterLevel + 0.7f, p.ToString());
                Assert.Less(p.Length, _s.BoundaryRadius - 20f, p.ToString());
                Assert.Greater(_graph.FindRoute(start, p, route), 0f);
            }
            // Spread over the island, and the landing is a real trek from the village start.
            float landing = MapPoint.Distance(start, plan.Landing);
            Assert.That(landing, Is.GreaterThan(300f));
            float maxSpread = 0f;
            foreach (MapPoint p in all) maxSpread = System.Math.Max(maxSpread, MapPoint.Distance(start, p));
            Assert.That(maxSpread, Is.GreaterThan(400f));
            TestContext.WriteLine($"landing {landing:F0} m from start, farthest site {maxSpread:F0} m");
        }
    }
}
