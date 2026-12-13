using System;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Multiplayer;
using UnityEngine;

namespace LacViet.Network
{
    /// <summary>
    /// Starts and stops multiplayer games (ADR-070).
    /// Internet: Unity Multiplayer Services sessions (Lobby for quick join / room codes + Relay, WSS on Web), player-hosted,
    /// the host is the authoritative server. LAN / dedicated server: direct UDP via UnityTransport.
    /// Also runs the command-line modes used by automated two-client tests (<see cref="MpLaunchArgs"/>).
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class MultiplayerBootstrap : MonoBehaviour
    {
        public static MultiplayerBootstrap Instance { get; private set; }

        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private NetworkMatchConfig config;
        [SerializeField] private LocalInputRig localRig;

        private MpLaunchArgs _args = new MpLaunchArgs();
        private ISession _session;
        private bool _busy;
        private float _nextTelemetry;
        private float _startedAt;
        private StreamWriter _log;

        /// <summary>Raised whenever <see cref="Status"/> or the connection state changes.</summary>
        public event Action StateChanged;

        public string Status { get; private set; } = "";
        public bool Busy => _busy;
        public bool InGame => networkManager != null && networkManager.IsListening && !networkManager.ShutdownInProgress;
        public bool IsHostOrServer => networkManager != null && networkManager.IsServer;
        /// <summary>Room code to share with friends (internet rooms only).</summary>
        public string RoomCode => _session != null ? _session.Code : null;
        /// <summary>Internet play needs the project linked to Unity Cloud (Project Settings &gt; Services).</summary>
        public bool OnlineAvailable => !string.IsNullOrEmpty(Application.cloudProjectId);
        /// <summary>WebGL cannot open UDP sockets; LAN/direct play is offered only on native platforms.</summary>
        public bool DirectAvailable => Application.platform != RuntimePlatform.WebGLPlayer;
        public NetworkManager Manager => networkManager;
        public NetworkMatchConfig Config => config;
        public MpLaunchArgs Args => _args;

        public void Setup(NetworkManager manager, NetworkMatchConfig matchConfig, LocalInputRig rig)
        {
            networkManager = manager;
            config = matchConfig;
            localRig = rig;
        }

        private void Awake()
        {
            Instance = this;
            Application.runInBackground = true; // several test clients on one PC; keep simulating unfocused
            _args = MpLaunchArgs.Parse(Environment.GetCommandLineArgs());
            if (Application.isBatchMode) Application.targetFrameRate = 30;

            if (networkManager == null) networkManager = GetComponent<NetworkManager>();
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.TickRate = (uint)Mathf.Max(10, config != null ? config.tickRate : 30);
            networkManager.ConnectionApprovalCallback = ApproveConnection;
            networkManager.OnClientConnectedCallback += OnClientConnected;
            networkManager.OnClientDisconnectCallback += OnClientDisconnected;
            if (localRig != null) localRig.Autopilot = _args.Bot;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (networkManager != null)
            {
                networkManager.OnClientConnectedCallback -= OnClientConnected;
                networkManager.OnClientDisconnectCallback -= OnClientDisconnected;
            }
            CloseLog();
        }

        private async void Start()
        {
            _startedAt = Time.realtimeSinceStartup;
            OpenLog();
            if (!_args.IsAutomated)
            {
                SetStatus(OnlineAvailable ? "Sẵn sàng" : "Chế độ internet chưa bật (dự án chưa liên kết Unity Cloud)");
                return;
            }

            Log($"AUTOMATED mode={_args.Mode} bot={_args.Bot} profile={_args.Profile}");
            switch (_args.Mode)
            {
                case MpLaunchMode.Server: StartDirect(asServer: true, asHost: false, _args.Address); break;
                case MpLaunchMode.Host: StartDirect(asServer: true, asHost: true, _args.Address); break;
                case MpLaunchMode.Client: StartDirect(asServer: false, asHost: false, _args.Address); break;
                case MpLaunchMode.RelayHost: await CreateRoomAsync(); break;
                case MpLaunchMode.RelayJoin: await JoinRoomAsync(await ReadCodeAsync()); break;
                case MpLaunchMode.Quick: await QuickPlayAsync(); break;
            }
        }

        private void Update()
        {
            float now = Time.realtimeSinceStartup;
            if (_args.QuitAfter > 0f && now - _startedAt >= _args.QuitAfter)
            {
                Log("QUIT after " + _args.QuitAfter.ToString("F0", CultureInfo.InvariantCulture) + "s");
                _args.QuitAfter = 0f;
                _ = LeaveAsync();
                CloseLog();
                Application.Quit();
            }
            if (_log != null && now >= _nextTelemetry)
            {
                _nextTelemetry = now + 1f;
                if (InGame) Log(DescribeMatch());
            }
        }

        // ------------------------------------------------------------------ direct (LAN / dedicated server)

        /// <summary>Starts a direct UDP game: dedicated server, host, or client to <paramref name="address"/>.</summary>
        public bool StartDirect(bool asServer, bool asHost, string address)
        {
            if (InGame || _busy) return false;
            var transport = (UnityTransport)networkManager.NetworkConfig.NetworkTransport;
            ushort port = _args.Port != 0 ? _args.Port : (config != null ? config.directPort : (ushort)7777);
            if (asServer) transport.SetConnectionData("0.0.0.0", port, "0.0.0.0");
            else transport.SetConnectionData(string.IsNullOrWhiteSpace(address) ? "127.0.0.1" : address.Trim(), port);

            bool ok = asHost ? networkManager.StartHost() : asServer ? networkManager.StartServer() : networkManager.StartClient();
            string what = asHost ? "Chủ phòng LAN" : asServer ? "Máy chủ" : "Kết nối tới " + address;
            SetStatus(ok ? $"{what} (cổng {port})" : $"Không khởi động được: {what}");
            Log($"DIRECT {(asHost ? "host" : asServer ? "server" : "client")} ok={ok} port={port}");
            return ok;
        }

        // ------------------------------------------------------------------ internet (Unity Multiplayer Services)

        /// <summary>Joins any open room with a free slot, or creates a new public one.</summary>
        public Task QuickPlayAsync() => RunSessionOp("Đang tìm trận...", async () =>
        {
            var quick = new QuickJoinOptions
            {
                Timeout = TimeSpan.FromSeconds(config != null ? config.quickJoinTimeoutSeconds : 4f),
                CreateSession = true,
            };
            return await MultiplayerService.Instance.MatchmakeSessionAsync(quick, NewSessionOptions(isPrivate: false));
        });

        /// <summary>Creates a private room; friends join with <see cref="RoomCode"/>.</summary>
        public Task CreateRoomAsync() => RunSessionOp("Đang tạo phòng...", async () =>
            await MultiplayerService.Instance.CreateSessionAsync(NewSessionOptions(isPrivate: true)));

        /// <summary>Joins a room by its code.</summary>
        public Task JoinRoomAsync(string code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (code.Length == 0)
            {
                SetStatus("Nhập mã phòng trước");
                return Task.CompletedTask;
            }
            return RunSessionOp("Đang vào phòng " + code + "...", async () =>
                await MultiplayerService.Instance.JoinSessionByCodeAsync(code));
        }

        private SessionOptions NewSessionOptions(bool isPrivate)
        {
            return new SessionOptions
            {
                MaxPlayers = config != null ? config.maxPlayers : 4,
                IsPrivate = isPrivate,
                Name = "LacViet-" + Guid.NewGuid().ToString("N").Substring(0, 6),
            }.WithRelayNetwork();
        }

        private async Task RunSessionOp(string pending, Func<Task<ISession>> op)
        {
            if (_busy || InGame) return;
            if (!OnlineAvailable)
            {
                SetStatus("Chưa bật chơi qua internet: dự án chưa liên kết Unity Cloud");
                return;
            }
            _busy = true;
            SetStatus(pending);
            try
            {
                await EnsureSignedInAsync();
                _session = await op();
                Log($"SESSION id={_session.Id} code={_session.Code} host={_session.IsHost} players={_session.PlayerCount}/{_session.MaxPlayers}");
                if (!string.IsNullOrEmpty(_args.CodeFile) && _session.IsHost && !string.IsNullOrEmpty(_session.Code))
                    File.WriteAllText(_args.CodeFile, _session.Code);
                _session.RemovedFromSession += OnRemovedFromSession;
                SetStatus(_session.IsHost ? "Đã tạo phòng. Mã: " + _session.Code : "Đã vào phòng " + _session.Code);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                Log("SESSION_ERROR " + e.GetType().Name + ": " + e.Message);
                SetStatus("Lỗi mạng: " + e.Message);
                _session = null;
                if (networkManager.IsListening) networkManager.Shutdown();
            }
            finally
            {
                _busy = false;
                StateChanged?.Invoke();
            }
        }

        private async Task EnsureSignedInAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                var options = new InitializationOptions();
                // Separate anonymous identities for several clients on one machine (automated tests).
                if (!string.IsNullOrEmpty(_args.Profile)) options.SetProfile(_args.Profile);
                await UnityServices.InitializeAsync(options);
            }
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        private async Task<string> ReadCodeAsync()
        {
            if (!string.IsNullOrEmpty(_args.Code)) return _args.Code;
            if (string.IsNullOrEmpty(_args.CodeFile)) return null;
            // Wait up to 120 s for the host process to write its room code.
            for (int i = 0; i < 240; i++)
            {
                if (File.Exists(_args.CodeFile))
                {
                    string c = File.ReadAllText(_args.CodeFile).Trim();
                    if (c.Length > 0) return c;
                }
                await Task.Delay(500);
            }
            return null;
        }

        private void OnRemovedFromSession()
        {
            Log("REMOVED_FROM_SESSION");
            _session = null;
            SetStatus("Đã rời phòng");
        }

        // ------------------------------------------------------------------ leaving

        /// <summary>Leaves the current game (room or direct) and returns to the menu.</summary>
        public async Task LeaveAsync()
        {
            ISession s = _session;
            _session = null;
            if (s != null)
            {
                s.RemovedFromSession -= OnRemovedFromSession;
                try { await s.LeaveAsync(); }
                catch (Exception e) { Debug.LogWarning("[MP] Leave failed: " + e.Message); }
            }
            if (networkManager != null && networkManager.IsListening) networkManager.Shutdown();
            if (localRig != null) localRig.Follow(null);
            SetStatus("Đã rời trận");
        }

        // ------------------------------------------------------------------ server rules

        // Spawn points handed out by approvals whose player object may not exist yet (clients that connect in the same
        // frame would otherwise all get the same point: found in the LAN test, T-073).
        private readonly System.Collections.Generic.List<(Vector3 pos, float until)> _reservedSpawns =
            new System.Collections.Generic.List<(Vector3, float)>();
        private int _approvals;

        private void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            float now = Time.realtimeSinceStartup;
            _reservedSpawns.RemoveAll(r => r.until < now);
            int players = NetworkPlayer.All.Count;
            int max = config != null ? config.maxPlayers : 4;
            // Approved-but-not-yet-spawned players count too (reservations also cover recently spawned ones).
            bool ok = MatchRules.CanJoin(Mathf.Max(players, _reservedSpawns.Count), max);
            response.Approved = ok;
            response.CreatePlayerObject = ok;
            response.Reason = ok ? null : "Phòng đã đủ " + max + " người";
            if (!ok) { Log($"REJECT client={request.ClientNetworkId} (full)"); return; }

            Vector3[] spawns = config != null ? config.spawnPoints : null;
            int reserved = _reservedSpawns.Count;
            var occupied = new Vector3[players + reserved];
            for (int i = 0; i < players; i++) occupied[i] = NetworkPlayer.All[i].transform.position;
            for (int i = 0; i < reserved; i++) occupied[players + i] = _reservedSpawns[i].pos;
            int index = MatchRules.PickSpawn(spawns, occupied, occupied.Length, _approvals++);
            if (index >= 0)
            {
                response.Position = spawns[index];
                response.Rotation = NetworkPlayer.FacingArenaCentre(spawns[index]);
                _reservedSpawns.Add((spawns[index], now + 5f));
                Log($"APPROVE client={request.ClientNetworkId} spawn={index}");
            }
        }

        private void OnClientConnected(ulong clientId)
        {
            Log($"CONNECTED client={clientId} local={networkManager.LocalClientId}");
            StateChanged?.Invoke();
        }

        private void OnClientDisconnected(ulong clientId)
        {
            bool self = !networkManager.IsServer || clientId == networkManager.LocalClientId;
            Log($"DISCONNECTED client={clientId} reason={networkManager.DisconnectReason}");
            if (self && !networkManager.IsServer)
            {
                string reason = networkManager.DisconnectReason;
                SetStatus(string.IsNullOrEmpty(reason) ? "Mất kết nối tới chủ phòng" : reason);
                if (localRig != null) localRig.Follow(null);
                _session = null;
            }
            StateChanged?.Invoke();
        }

        // ------------------------------------------------------------------ status & evidence

        /// <summary>Round-trip time to the server in ms (0 on the host / server).</summary>
        public ulong RttMs
        {
            get
            {
                if (!InGame || networkManager.IsServer) return 0;
                NetworkPlayer local = NetworkPlayer.Local;
                if (local != null && local.MeasuredRttMs >= 0f) return (ulong)Mathf.RoundToInt(local.MeasuredRttMs);
                var t = networkManager.NetworkConfig.NetworkTransport as UnityTransport;
                return t != null ? t.GetCurrentRtt(NetworkManager.ServerClientId) : 0;
            }
        }

        private void SetStatus(string s)
        {
            Status = s;
            Debug.Log("[MP] " + s);
            StateChanged?.Invoke();
        }

        public string DescribeMatch()
        {
            var sb = new StringBuilder(256);
            sb.Append("STATE role=").Append(networkManager.IsHost ? "host" : networkManager.IsServer ? "server" : "client")
              .Append(" me=").Append(networkManager.LocalClientId)
              .Append(" rtt=").Append(RttMs)
              .Append(" players=").Append(NetworkPlayer.All.Count);
            for (int i = 0; i < NetworkPlayer.All.Count; i++)
            {
                NetworkPlayer p = NetworkPlayer.All[i];
                if (p == null) continue;
                Vector3 pos = p.transform.position;
                sb.Append(" | P").Append(p.OwnerClientId)
                  .Append(" hp=").Append(p.Health.ToString("F0", CultureInfo.InvariantCulture))
                  .Append(" alive=").Append(p.IsAliveNet ? 1 : 0)
                  .Append(" k=").Append(p.Kills).Append(" d=").Append(p.Deaths)
                  .Append(" w=").Append(p.WeaponIndex)
                  .Append(" pos=").Append(pos.x.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                  .Append(pos.y.ToString("F2", CultureInfo.InvariantCulture)).Append(',')
                  .Append(pos.z.ToString("F2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private void OpenLog()
        {
            if (string.IsNullOrEmpty(_args.LogPath)) return;
            try
            {
                _log = new StreamWriter(_args.LogPath, append: true, Encoding.UTF8) { AutoFlush = true };
                NetworkPlayer.ServerTrace = Log;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MP] Cannot open telemetry log: " + e.Message);
            }
        }

        private void CloseLog()
        {
            if (NetworkPlayer.ServerTrace == (Action<string>)Log) NetworkPlayer.ServerTrace = null;
            _log?.Dispose();
            _log = null;
        }

        private void Log(string line)
        {
            float t = Time.realtimeSinceStartup - _startedAt;
            string s = $"[{DateTime.UtcNow:HH:mm:ss.fff}Z t={t.ToString("F1", CultureInfo.InvariantCulture)}] {line}";
            Debug.Log("[MP] " + s);
            _log?.WriteLine(s);
        }
    }
}
