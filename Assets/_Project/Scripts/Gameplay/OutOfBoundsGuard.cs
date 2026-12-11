using System.Collections.Generic;
using LacViet.Player;
using UnityEngine;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Safety net for the open map: a character that ends up below the sea floor or outside the play boundary
    /// (e.g. pushed through a seam by a physics glitch) is put back on the nearest spawn point. The invisible
    /// boundary walls normally stop this from ever triggering; the guard logs when it does so QA can find the cause.
    /// </summary>
    public sealed class OutOfBoundsGuard : MonoBehaviour
    {
        [SerializeField] private float minY = -6f;
        [SerializeField] private float maxRadius = 560f;
        [SerializeField] private float checkInterval = 0.5f;
        [SerializeField] private List<CharacterMotor> tracked = new List<CharacterMotor>();
        [SerializeField] private List<Vector3> spawnPoints = new List<Vector3>();

        private float _next;

        public int Rescues { get; private set; }

        public void Setup(List<CharacterMotor> motors, List<Vector3> spawns, float lowestY, float boundaryRadius)
        {
            tracked = motors;
            spawnPoints = spawns;
            minY = lowestY;
            maxRadius = boundaryRadius;
        }

        private void Update()
        {
            if (Time.time < _next) return;
            _next = Time.time + checkInterval;
            for (int i = 0; i < tracked.Count; i++)
            {
                CharacterMotor m = tracked[i];
                if (m == null) continue;
                Vector3 p = m.transform.position;
                if (p.y >= minY && p.x * p.x + p.z * p.z <= maxRadius * maxRadius) continue;
                Vector3 best = Nearest(p);
                Debug.LogWarning($"[OutOfBoundsGuard] {m.name} out of bounds at {p}; moved to {best}");
                m.Teleport(best, m.transform.eulerAngles.y);
                Rescues++;
            }
        }

        private Vector3 Nearest(Vector3 p)
        {
            Vector3 best = spawnPoints.Count > 0 ? spawnPoints[0] : Vector3.up * 10f;
            float bestD = float.MaxValue;
            foreach (Vector3 s in spawnPoints)
            {
                float d = (s.x - p.x) * (s.x - p.x) + (s.z - p.z) * (s.z - p.z);
                if (d < bestD) { bestD = d; best = s; }
            }
            return best;
        }
    }
}
