using System.Collections.Generic;
using LacViet.AI;
using LacViet.Combat;
using LacViet.Player;
using UnityEngine;

namespace LacViet.Gameplay
{
    /// <summary>
    /// Test-arena helper for M2 (not Battle Royale rules): revives fallen fighters at their spawn point after a delay,
    /// so combat and bots can be play-tested continuously. M4 replaces this with match flow (elimination, victory).
    /// </summary>
    public sealed class ArenaRespawner : MonoBehaviour
    {
        [SerializeField] private float respawnDelay = 4f;
        [SerializeField] private List<Fighter> fighters = new List<Fighter>();

        private readonly List<Vector3> _spawns = new List<Vector3>();
        private readonly List<float> _deadTime = new List<float>();

        public void Setup(List<Fighter> tracked, float delay)
        {
            fighters = tracked;
            respawnDelay = delay;
        }

        private void Start()
        {
            _spawns.Clear();
            _deadTime.Clear();
            for (int i = 0; i < fighters.Count; i++)
            {
                _spawns.Add(fighters[i] != null ? fighters[i].transform.position : Vector3.zero);
                _deadTime.Add(-1f);
            }
        }

        private void Update()
        {
            for (int i = 0; i < fighters.Count; i++)
            {
                Fighter f = fighters[i];
                if (f == null || f.Health == null) continue;
                if (f.IsAlive) { _deadTime[i] = -1f; continue; }
                if (_deadTime[i] < 0f) { _deadTime[i] = Time.time; continue; }
                if (Time.time - _deadTime[i] < respawnDelay) continue;

                f.Revive();
                var motor = f.GetComponent<CharacterMotor>();
                if (motor != null) motor.Teleport(_spawns[i], 0f);
                var qg = f.GetComponent<QingGongController>();
                if (qg != null) qg.ResetState();
                var bot = f.GetComponent<BotController>();
                if (bot != null) bot.ResetBrain();
                _deadTime[i] = -1f;
            }
        }
    }
}
