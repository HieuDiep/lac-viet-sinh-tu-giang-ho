using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>
    /// Tells which landmark the player is in, with hysteresis (enter at radius, leave at radius * exitFactor) so the
    /// name does not flicker at the border. Pure logic; <see cref="LandmarkToast"/> shows the result.
    /// </summary>
    public sealed class LandmarkTracker
    {
        private readonly List<ResolvedLandmark> _landmarks;
        private readonly float _exitFactor;
        private readonly HashSet<string> _visited = new HashSet<string>();

        public int CurrentIndex { get; private set; } = -1;
        public int VisitedCount => _visited.Count;
        public IReadOnlyList<ResolvedLandmark> Landmarks => _landmarks;

        public LandmarkTracker(IEnumerable<ResolvedLandmark> landmarks, float exitFactor = 1.15f)
        {
            _landmarks = new List<ResolvedLandmark>(landmarks);
            _exitFactor = exitFactor < 1f ? 1f : exitFactor;
        }

        public bool HasVisited(string id) => _visited.Contains(id);

        /// <summary>Updates with the player position. Returns the index of a landmark just entered, otherwise -1.</summary>
        public int Update(MapPoint p)
        {
            if (CurrentIndex >= 0)
            {
                ResolvedLandmark cur = _landmarks[CurrentIndex];
                if (MapPoint.Distance(p, cur.Center) <= cur.Radius * _exitFactor)
                {
                    // Still inside; a smaller landmark nested inside the current one wins (e.g. a cave in hills).
                    int inner = Nearest(p, CurrentIndex, cur.Radius);
                    if (inner < 0) return -1;
                    return Enter(inner);
                }
                CurrentIndex = -1;
            }
            int idx = Nearest(p, -1, float.MaxValue);
            return idx >= 0 ? Enter(idx) : -1;
        }

        private int Enter(int idx)
        {
            CurrentIndex = idx;
            _visited.Add(_landmarks[idx].Id);
            return idx;
        }

        private int Nearest(MapPoint p, int skip, float smallerThan)
        {
            int best = -1;
            float bestR = float.MaxValue;
            for (int i = 0; i < _landmarks.Count; i++)
            {
                if (i == skip) continue;
                ResolvedLandmark l = _landmarks[i];
                if (l.Radius >= smallerThan) continue;
                if (MapPoint.Distance(p, l.Center) > l.Radius) continue;
                if (l.Radius < bestR) { bestR = l.Radius; best = i; }
            }
            return best;
        }
    }
}
