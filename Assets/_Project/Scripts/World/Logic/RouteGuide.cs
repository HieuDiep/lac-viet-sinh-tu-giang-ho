using System;
using System.Collections.Generic;

namespace LacViet.World
{
    /// <summary>
    /// Turn-by-turn guidance to one destination (T-092): keeps a route from <see cref="RouteGraph"/> up to date while
    /// the player walks (re-plans after <see cref="ReplanDistance"/> metres or <see cref="ReplanSeconds"/>), and gives
    /// the remaining distance and the next waypoint to walk towards. Pure C#; the minimap draws it.
    /// </summary>
    public sealed class RouteGuide
    {
        private readonly RouteGraph _graph;
        private readonly List<MapPoint> _route = new List<MapPoint>();
        private MapPoint _plannedFrom;
        private float _sinceReplan;
        private bool _dirty = true;

        public RouteGuide(RouteGraph graph, float arriveRadius = 6f, float replanDistance = 8f, float replanSeconds = 1.5f,
                          float lookAhead = 7f)
        {
            _graph = graph ?? throw new ArgumentNullException(nameof(graph));
            ArriveRadius = arriveRadius;
            ReplanDistance = replanDistance;
            ReplanSeconds = replanSeconds;
            LookAhead = lookAhead;
        }

        public float ArriveRadius { get; }
        public float ReplanDistance { get; }
        public float ReplanSeconds { get; }
        /// <summary>The next waypoint is the first route point farther than this from the player.</summary>
        public float LookAhead { get; }

        public bool HasTarget { get; private set; }
        public MapPoint Target { get; private set; }
        public string TargetId { get; private set; }
        public IReadOnlyList<MapPoint> Route => _route;
        public float RemainingDistance { get; private set; }
        public MapPoint NextWaypoint { get; private set; }
        public bool Arrived { get; private set; }
        public int Replans { get; private set; }

        public void SetTarget(string id, MapPoint target)
        {
            if (HasTarget && id == TargetId && MapPoint.Distance(target, Target) < 0.5f) return;
            HasTarget = true;
            TargetId = id;
            Target = target;
            _dirty = true;
        }

        /// <summary>Moving targets (a boat, a beast) update their position without forcing an immediate re-plan.</summary>
        public void MoveTarget(MapPoint target)
        {
            if (!HasTarget) return;
            if (MapPoint.Distance(target, Target) > ReplanDistance) _dirty = true;
            Target = target;
        }

        public void ClearTarget()
        {
            HasTarget = false;
            TargetId = null;
            _route.Clear();
            RemainingDistance = 0f;
            Arrived = false;
        }

        /// <summary>Call every frame (or less) with the player's position.</summary>
        public void Update(float dt, MapPoint player)
        {
            if (!HasTarget) return;
            _sinceReplan += dt;
            if (_dirty || _sinceReplan >= ReplanSeconds || MapPoint.Distance(player, _plannedFrom) > ReplanDistance)
            {
                _graph.FindRoute(player, Target, _route);
                _plannedFrom = player;
                _sinceReplan = 0f;
                _dirty = false;
                Replans++;
            }
            else if (_route.Count > 0)
            {
                _route[0] = player; // keep the line attached to the player between re-plans
            }

            // Remaining distance and next waypoint measured from the player along the route.
            Arrived = MapPoint.Distance(player, Target) <= ArriveRadius;
            float rem = 0f;
            MapPoint next = Target;
            bool found = false;
            for (int i = 1; i < _route.Count; i++)
            {
                rem += MapPoint.Distance(_route[i - 1], _route[i]);
                if (!found && MapPoint.Distance(player, _route[i]) > LookAhead)
                {
                    next = _route[i];
                    found = true;
                }
            }
            RemainingDistance = Arrived ? 0f : rem;
            NextWaypoint = next;
        }

        /// <summary>World yaw (degrees, 0 = +z north, 90 = +x east) from the player to the next waypoint.</summary>
        public float BearingFrom(MapPoint player) => MapMath.YawOf(NextWaypoint - player);
    }
}
