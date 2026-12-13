using LacViet.Combat;
using UnityEngine;

namespace LacViet.Network
{
    /// <summary>Multiplayer match settings (CLAUDE.md: balance values live in ScriptableObjects, not in code).</summary>
    [CreateAssetMenu(menuName = "LacViet/Network/Match Config", fileName = "NetworkMatchConfig")]
    public sealed class NetworkMatchConfig : ScriptableObject
    {
        [Header("Room")]
        [Min(2)] public int maxPlayers = 4;
        [Tooltip("UDP port for direct (LAN / dedicated server) games.")]
        public ushort directPort = 7777;
        [Tooltip("Netcode tick rate (Hz). Input is sent and state replicated at this rate.")]
        [Range(10, 60)] public int tickRate = 30;
        [Tooltip("Seconds Quick Join searches for an open room before creating one.")]
        [Min(1f)] public float quickJoinTimeoutSeconds = 4f;

        [Header("Rules")]
        [Tooltip("Seconds a defeated player waits before respawning.")]
        [Min(0f)] public float respawnSeconds = 5f;
        [Tooltip("Weapons every player carries; the Switch button (Tab / Đổi) cycles them. Pickups/loot come with M4.")]
        public WeaponConfig[] loadout = new WeaponConfig[0];
        [Tooltip("World-space spawn points on open ground with clear paths between them (MPSceneBuilder writes the arena's set). " +
                 "Respawns use the point farthest from living players.")]
        public Vector3[] spawnPoints =
        {
            new Vector3(-8f, 0.1f, -4f), new Vector3(8f, 0.1f, 2f), new Vector3(8f, 0.1f, -4f), new Vector3(-8f, 0.1f, 2f),
        };

        [Header("Test autopilot (-mpBot)")]
        [Tooltip("Autopilot attacks when the target is closer than this (m).")]
        [Min(0.5f)] public float botAttackRange = 1.8f;
        [Tooltip("Seconds between autopilot swings.")]
        [Min(0.1f)] public float botAttackInterval = 0.9f;
    }
}
