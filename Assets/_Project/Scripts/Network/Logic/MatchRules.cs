using UnityEngine;

namespace LacViet.Network
{
    /// <summary>Pure match rules (unit tested): who may join, where players spawn.</summary>
    public static class MatchRules
    {
        /// <summary>Approves a connection while fewer than <paramref name="maxPlayers"/> players are in.</summary>
        public static bool CanJoin(int connectedPlayers, int maxPlayers) => maxPlayers > 0 && connectedPlayers < maxPlayers;

        /// <summary>
        /// Picks the spawn point farthest from every living player (ties: lowest index). With no other players, uses
        /// <paramref name="fallbackIndex"/> so the first players spread over the points in join order.
        /// </summary>
        public static int PickSpawn(Vector3[] spawns, Vector3[] occupied, int occupiedCount, int fallbackIndex)
        {
            if (spawns == null || spawns.Length == 0) return -1;
            if (occupied == null || occupiedCount <= 0)
                return ((fallbackIndex % spawns.Length) + spawns.Length) % spawns.Length;

            int best = 0;
            float bestDist = -1f;
            for (int i = 0; i < spawns.Length; i++)
            {
                float nearest = float.MaxValue;
                for (int j = 0; j < occupiedCount && j < occupied.Length; j++)
                {
                    float d = (spawns[i] - occupied[j]).sqrMagnitude;
                    if (d < nearest) nearest = d;
                }
                if (nearest > bestDist + 1e-4f)
                {
                    bestDist = nearest;
                    best = i;
                }
            }
            return best;
        }
    }
}
