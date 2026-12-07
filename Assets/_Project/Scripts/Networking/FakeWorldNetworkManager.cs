using System;
using System.Threading.Tasks;
using FakeWorld.Core;
using UnityEngine;
#if FAKEWORLD_NGO
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
#endif

namespace FakeWorld.Networking
{
    /// <summary>
    /// High-level coordinator for FAKEWORLD's two-player Netcode for GameObjects prototype.
    /// Supports both zero-setup LAN/Localhost testing and Unity Relay online sessions.
    /// </summary>
    public sealed class FakeWorldNetworkManager : MonoBehaviour
    {
        public static FakeWorldNetworkManager Instance { get; private set; }

        [SerializeField] private Vector3[] spawnPoints =
        {
            new Vector3(-6.5f, 0.1f, -18.5f),
            new Vector3(-3.2f, 0.1f, -18.5f)
        };

        public string ActiveJoinCode { get; private set; } = string.Empty;
        public string StatusMessage { get; private set; } = "Solo Mode";
        public bool IsMultiplayerRunning
        {
            get
            {
#if FAKEWORLD_NGO
                return NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
#else
                return false;
#endif
            }
        }

        public int ConnectedPlayerCount
        {
            get
            {
#if FAKEWORLD_NGO
                if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening)
                {
                    return 1;
                }

                if (NetworkManager.Singleton.IsServer)
                {
                    return NetworkManager.Singleton.ConnectedClientsIds.Count;
                }

                return FindObjectsByType<NetworkPlayerAvatar>(FindObjectsSortMode.None).Length;
#else
                return 1;
#endif
            }
        }

        public event Action<string> OnStatusChanged;
        public event Action<string, string, bool> OnLocalChatFallback;

        private RelaySessionService _relayService;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _relayService = GetComponent<RelaySessionService>();
            if (_relayService == null)
            {
                _relayService = gameObject.AddComponent<RelaySessionService>();
            }
        }

        private void OnDestroy()
        {
            UnsubscribeNetcodeCallbacks();
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void SetSpawnPoints(Vector3[] points)
        {
            if (points != null && points.Length > 0)
            {
                spawnPoints = points;
            }
        }

        public Vector3 GetSpawnPointForClient(ulong clientId)
        {
            if (spawnPoints == null || spawnPoints.Length == 0)
            {
                return new Vector3(-6.5f, 0.1f, -18.5f);
            }

            int idx = (int)(clientId % (ulong)spawnPoints.Length);
            return spawnPoints[idx];
        }

        /// <summary>
        /// Launches the multiplayer mode configured in GameSessionConfig (HostLAN, ClientLAN, HostRelay, ClientRelay).
        /// Returns false if Netcode or NetworkPlayer.prefab is not yet prepared so caller can fall back safely to Solo.
        /// </summary>
        public async Task<bool> StartConfiguredSessionAsync()
        {
            if (!GameSessionConfig.IsMultiplayerMode)
            {
                UpdateStatus("Solo Mode (Hanoi Old Quarter)");
                return false;
            }

#if FAKEWORLD_NGO
            if (!EnsureNetworkManagerReady(out string error))
            {
                UpdateStatus(error);
                FakeWorldGameManager.Instance?.ShowNotification(error, new Color(0.95f, 0.42f, 0.25f));
                return false;
            }

            SubscribeNetcodeCallbacks();

            switch (GameSessionConfig.LaunchMode)
            {
                case SessionLaunchMode.HostLan:
                    return StartHostLan(GameSessionConfig.ServerPort);

                case SessionLaunchMode.ClientLan:
                    return StartClientLan(GameSessionConfig.ServerAddress, GameSessionConfig.ServerPort);

                case SessionLaunchMode.HostRelay:
                    return await StartHostRelayAsync();

                case SessionLaunchMode.ClientRelay:
                    return await StartClientRelayAsync(GameSessionConfig.RelayJoinCode);

                default:
                    return false;
            }
#else
            await Task.CompletedTask;
            UpdateStatus("Netcode for GameObjects package not found; running Solo Mode.");
            return false;
#endif
        }

        public bool StartHostLan(ushort port = GameConstants.DefaultServerPort)
        {
#if FAKEWORLD_NGO
            if (!EnsureNetworkManagerReady(out string error))
            {
                UpdateStatus(error);
                return false;
            }

            ShutdownIfListening();
            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
            {
                transport.SetConnectionData("0.0.0.0", port);
            }

            bool started = NetworkManager.Singleton.StartHost();
            ActiveJoinCode = $"LAN:{port}";
            UpdateStatus(started
                ? $"Hosting LAN on port {port} (Connect via 127.0.0.1:{port} or Host LAN IP)"
                : "Failed to start LAN Host.");
            return started;
#else
            return false;
#endif
        }

        public bool StartClientLan(string address = GameConstants.DefaultServerAddress, ushort port = GameConstants.DefaultServerPort)
        {
#if FAKEWORLD_NGO
            if (!EnsureNetworkManagerReady(out string error))
            {
                UpdateStatus(error);
                return false;
            }

            ShutdownIfListening();
            string cleanIp = string.IsNullOrWhiteSpace(address) ? GameConstants.DefaultServerAddress : address.Trim();
            UnityTransport transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
            if (transport != null)
            {
                transport.SetConnectionData(cleanIp, port);
            }

            bool started = NetworkManager.Singleton.StartClient();
            ActiveJoinCode = $"{cleanIp}:{port}";
            UpdateStatus(started
                ? $"Connecting to Host at {cleanIp}:{port}..."
                : $"Failed to connect to {cleanIp}:{port}.");
            return started;
#else
            return false;
#endif
        }

        public async Task<bool> StartHostRelayAsync()
        {
            UpdateStatus("Creating Unity Relay session...");
            RelayConnectResult result = await _relayService.CreateRelayHostSessionAsync(GameConstants.MaxPrototypePlayers);
            if (!result.Success)
            {
                UpdateStatus(result.Message);
                FakeWorldGameManager.Instance?.ShowNotification(result.Message, new Color(0.95f, 0.45f, 0.24f));
                return false;
            }

            ActiveJoinCode = result.JoinCode;
            UpdateStatus(result.Message);
            FakeWorldGameManager.Instance?.ShowNotification(result.Message, new Color(0.24f, 0.84f, 0.56f));
            return true;
        }

        public async Task<bool> StartClientRelayAsync(string joinCode)
        {
            UpdateStatus($"Joining Unity Relay code {joinCode}...");
            RelayConnectResult result = await _relayService.JoinRelaySessionAsync(joinCode);
            if (!result.Success)
            {
                UpdateStatus(result.Message);
                FakeWorldGameManager.Instance?.ShowNotification(result.Message, new Color(0.95f, 0.45f, 0.24f));
                return false;
            }

            ActiveJoinCode = result.JoinCode;
            UpdateStatus(result.Message);
            FakeWorldGameManager.Instance?.ShowNotification(result.Message, new Color(0.24f, 0.84f, 0.56f));
            return true;
        }

        public async void ShutdownSession()
        {
            await _relayService.LeaveRelaySessionAsync();
            ShutdownIfListening();
            ActiveJoinCode = string.Empty;
            GameSessionConfig.LaunchMode = SessionLaunchMode.Solo;
            UpdateStatus("Disconnected - Solo Mode");
        }

        public void SendPublicChat(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return;
            }

            if (NetworkPlayerAvatar.LocalOwnedAvatar != null && IsMultiplayerRunning)
            {
                NetworkPlayerAvatar.LocalOwnedAvatar.SendChatMessage(message);
            }
            else
            {
                OnLocalChatFallback?.Invoke(GameSessionConfig.PlayerDisplayName, message.Trim(), false);
            }
        }

#if FAKEWORLD_NGO
        private bool EnsureNetworkManagerReady(out string error)
        {
            error = string.Empty;
            if (NetworkManager.Singleton == null)
            {
                error = "NetworkManager not found in scene. Run Unity Menu: FAKEWORLD -> Setup Project & Build Scenes/Prefabs.";
                return false;
            }

            if (NetworkManager.Singleton.NetworkConfig == null || NetworkManager.Singleton.NetworkConfig.PlayerPrefab == null)
            {
                error = "NetworkPlayer.prefab is not assigned on NetworkManager. Run Unity Menu: FAKEWORLD -> Setup Project & Build Scenes/Prefabs.";
                return false;
            }

            return true;
        }

        private void SubscribeNetcodeCallbacks()
        {
            if (NetworkManager.Singleton == null)
            {
                return;
            }

            UnsubscribeNetcodeCallbacks();
            NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnected;
        }

        private void UnsubscribeNetcodeCallbacks()
        {
            if (NetworkManager.Singleton == null)
            {
                return;
            }

            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnected;
        }

        private void HandleClientConnected(ulong clientId)
        {
            int count = ConnectedPlayerCount;
            UpdateStatus($"Connected! Players in Hanoi: {count}/{GameConstants.MaxPrototypePlayers} ({ActiveJoinCode})");
        }

        private void HandleClientDisconnected(ulong clientId)
        {
            UpdateStatus($"Player {clientId} disconnected. Active players: {ConnectedPlayerCount}");
        }

        private void ShutdownIfListening()
        {
            if (NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening)
            {
                NetworkManager.Singleton.Shutdown();
            }
        }
#else
        private void UnsubscribeNetcodeCallbacks() { }
        private void ShutdownIfListening() { }
#endif

        private void UpdateStatus(string msg)
        {
            StatusMessage = msg;
            Debug.Log($"[FAKEWORLD Net] {msg}");
            OnStatusChanged?.Invoke(msg);
        }
    }
}
