using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>
    /// Road network of the map for route guidance ("chỉ đường", T-092): the dirt paths from
    /// <see cref="HaLongMapSettings.paths"/> sampled every few metres, joined where they meet, plus one hub node per
    /// landmark linked to the roads that reach it. <see cref="FindRoute"/> runs Dijkstra from any point to any point:
    /// walking off-road costs <see cref="OffroadPenalty"/> times the distance, so routes follow roads when that is not
    /// much longer and cut straight across otherwise. Pure C#, allocation-free per query after construction.
    /// </summary>
    public sealed class RouteGraph
    {
        private readonly List<MapPoint> _nodes = new List<MapPoint>();
        private readonly List<List<int>> _adj = new List<List<int>>();
        private readonly List<List<float>> _cost = new List<List<float>>();

        // Query buffers (nodes + virtual start + virtual end).
        private float[] _dist;
        private int[] _prev;
        private bool[] _done;
        private readonly int[] _nearStart;
        private readonly int[] _nearEnd;
        private readonly float[] _nearStartD;
        private readonly float[] _nearEndD;
        private readonly List<MapPoint> _reverse = new List<MapPoint>();

        public float OffroadPenalty { get; }
        public int NodeCount => _nodes.Count;
        public IReadOnlyList<MapPoint> Nodes => _nodes;
        public IReadOnlyList<int> NeighboursOf(int node) => _adj[node];

        /// <param name="nodeSpacing">Roads are sampled this often (m).</param>
        /// <param name="mergeDistance">Road samples closer than this become one junction node.</param>
        /// <param name="offroadPenalty">Cost multiplier for walking off-road (≥ 1).</param>
        /// <param name="links">How many nearby road nodes the start and end of a query connect to.</param>
        public RouteGraph(HaLongMapSettings settings, IEnumerable<ResolvedLandmark> landmarks,
                          float nodeSpacing = 12f, float mergeDistance = 7f, float offroadPenalty = 1.6f, int links = 4)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            OffroadPenalty = Math.Max(1f, offroadPenalty);
            links = Math.Max(1, links);
            _nearStart = new int[links];
            _nearEnd = new int[links];
            _nearStartD = new float[links];
            _nearEndD = new float[links];

            foreach (LineSpec path in settings.paths)
            {
                if (path.points == null || path.points.Length < 2) continue;
                int prev = -1;
                for (int s = 0; s < path.points.Length - 1; s++)
                {
                    MapPoint a = path.points[s], b = path.points[s + 1];
                    float len = MapPoint.Distance(a, b);
                    int steps = Math.Max(1, (int)Math.Ceiling(len / Math.Max(1f, nodeSpacing)));
                    for (int k = s == 0 ? 0 : 1; k <= steps; k++)
                    {
                        float t = (float)k / steps;
                        int node = AddOrMerge(new MapPoint(a.x + (b.x - a.x) * t, a.z + (b.z - a.z) * t), mergeDistance);
                        if (prev >= 0 && prev != node) Link(prev, node, MapPoint.Distance(_nodes[prev], _nodes[node]));
                        prev = node;
                    }
                }
            }

            // Landmark hubs: walk (off-road) from the landmark centre to the nearest node of every road that comes
            // close. This joins roads that end at the same village without touching each other.
            if (landmarks != null)
            {
                int roadNodes = _nodes.Count;
                foreach (ResolvedLandmark lm in landmarks)
                {
                    int hub = AddNode(lm.Center);
                    float reach = Math.Max(20f, lm.Radius);
                    int nearest = -1;
                    float nearestD = float.MaxValue;
                    for (int i = 0; i < roadNodes; i++)
                    {
                        float d = MapPoint.Distance(lm.Center, _nodes[i]);
                        if (d <= reach) Link(hub, i, d * OffroadPenalty);
                        if (d < nearestD) { nearestD = d; nearest = i; }
                    }
                    // Offshore rocks and piers far from any road still join the network.
                    if (_adj[hub].Count == 0 && nearest >= 0) Link(hub, nearest, nearestD * OffroadPenalty);
                }
            }

            _dist = new float[_nodes.Count + 2];
            _prev = new int[_nodes.Count + 2];
            _done = new bool[_nodes.Count + 2];
        }

        private int AddNode(MapPoint p)
        {
            _nodes.Add(p);
            _adj.Add(new List<int>(4));
            _cost.Add(new List<float>(4));
            return _nodes.Count - 1;
        }

        private int AddOrMerge(MapPoint p, float mergeDistance)
        {
            for (int i = 0; i < _nodes.Count; i++)
                if (MapPoint.Distance(_nodes[i], p) < mergeDistance) return i;
            return AddNode(p);
        }

        private void Link(int a, int b, float cost)
        {
            if (_adj[a].Contains(b)) return;
            _adj[a].Add(b); _cost[a].Add(cost);
            _adj[b].Add(a); _cost[b].Add(cost);
        }

        /// <summary>
        /// Writes the route from <paramref name="from"/> to <paramref name="to"/> into <paramref name="route"/>
        /// (cleared first; first point = from, last = to) and returns its walking length in metres.
        /// </summary>
        public float FindRoute(MapPoint from, MapPoint to, List<MapPoint> route)
        {
            route.Clear();
            int n = _nodes.Count;
            int start = n, end = n + 1;
            Nearest(from, _nearStart, _nearStartD);
            Nearest(to, _nearEnd, _nearEndD);

            for (int i = 0; i < n + 2; i++) { _dist[i] = float.MaxValue; _prev[i] = -1; _done[i] = false; }
            _dist[start] = 0f;
            // Direct off-road walk is always a candidate.
            _dist[end] = MapPoint.Distance(from, to) * OffroadPenalty;
            _prev[end] = start;
            for (int k = 0; k < _nearStart.Length; k++)
            {
                int i = _nearStart[k];
                if (i < 0) continue;
                float c = _nearStartD[k] * OffroadPenalty;
                if (c < _dist[i]) { _dist[i] = c; _prev[i] = start; }
            }
            _done[start] = true;

            while (true)
            {
                int u = -1;
                float best = float.MaxValue;
                for (int i = 0; i < n + 2; i++)
                    if (!_done[i] && _dist[i] < best) { best = _dist[i]; u = i; }
                if (u < 0 || u == end) break;
                _done[u] = true;
                List<int> adj = _adj[u];
                List<float> cost = _cost[u];
                for (int e = 0; e < adj.Count; e++)
                {
                    int v = adj[e];
                    float d = best + cost[e];
                    if (d < _dist[v]) { _dist[v] = d; _prev[v] = u; }
                }
                for (int k = 0; k < _nearEnd.Length; k++)
                {
                    if (_nearEnd[k] != u) continue;
                    float d = best + _nearEndD[k] * OffroadPenalty;
                    if (d < _dist[end]) { _dist[end] = d; _prev[end] = u; }
                }
            }

            _reverse.Clear();
            _reverse.Add(to);
            for (int v = _prev[end]; v >= 0 && v != start; v = _prev[v]) _reverse.Add(_nodes[v]);
            _reverse.Add(from);
            float length = 0f;
            for (int i = _reverse.Count - 1; i >= 0; i--)
            {
                MapPoint p = _reverse[i];
                if (route.Count > 0)
                {
                    float d = MapPoint.Distance(route[route.Count - 1], p);
                    if (d < 0.01f) continue;
                    length += d;
                }
                route.Add(p);
            }
            if (route.Count == 1) route.Add(to); // from == to
            return length;
        }

        private void Nearest(MapPoint p, int[] idx, float[] dist)
        {
            for (int k = 0; k < idx.Length; k++) { idx[k] = -1; dist[k] = float.MaxValue; }
            for (int i = 0; i < _nodes.Count; i++)
            {
                float d = MapPoint.Distance(p, _nodes[i]);
                if (d >= dist[idx.Length - 1]) continue;
                int k = idx.Length - 1;
                while (k > 0 && dist[k - 1] > d) { idx[k] = idx[k - 1]; dist[k] = dist[k - 1]; k--; }
                idx[k] = i; dist[k] = d;
            }
        }

        /// <summary>Length of a polyline (m).</summary>
        public static float Length(IReadOnlyList<MapPoint> route)
        {
            float l = 0f;
            for (int i = 1; i < route.Count; i++) l += MapPoint.Distance(route[i - 1], route[i]);
            return l;
        }
    }
}
