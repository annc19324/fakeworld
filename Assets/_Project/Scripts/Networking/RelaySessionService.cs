using System;
using System.Threading.Tasks;
using FakeWorld.Core;
using UnityEngine;
#if FAKEWORLD_UGS_AUTH
using Unity.Services.Authentication;
using Unity.Services.Core;
#endif
#if FAKEWORLD_UGS_MULTIPLAYER
using Unity.Services.Multiplayer;
#endif

namespace FakeWorld.Networking
{
    public sealed class RelayConnectResult
    {
        public bool Success;
        public string JoinCode;
        public string Message;
    }

    /// <summary>
    /// Integrates Unity Authentication and Unity 6 Unified Multiplayer Services (Relay)
    /// for online two-player sessions without port forwarding.
    /// </summary>
    public sealed class RelaySessionService : MonoBehaviour
    {
#if FAKEWORLD_UGS_MULTIPLAYER
        private ISession _activeSession;
#endif

        public bool IsRelaySessionActive
        {
            get
            {
#if FAKEWORLD_UGS_MULTIPLAYER
                return _activeSession != null;
#else
                return false;
#endif
            }
        }

        public async Task<RelayConnectResult> CreateRelayHostSessionAsync(int maxPlayers = GameConstants.MaxPrototypePlayers)
        {
#if FAKEWORLD_UGS_MULTIPLAYER && FAKEWORLD_UGS_AUTH
            try
            {
                bool signedIn = await EnsureServicesInitializedAsync();
                if (!signedIn)
                {
                    return new RelayConnectResult
                    {
                        Success = false,
                        Message = "Unity Services initialization failed. Link a Unity Project ID in Project Settings > Services, or use Local/LAN multiplayer."
                    };
                }

                SessionOptions options = new SessionOptions
                {
                    MaxPlayers = Mathf.Max(2, maxPlayers),
                    Name = $"FAKEWORLD_{GameSessionConfig.PlayerDisplayName}"
                }.WithRelayNetwork();

                IHostSession hostSession = await MultiplayerService.Instance.CreateSessionAsync(options);
                _activeSession = hostSession;

                return new RelayConnectResult
                {
                    Success = true,
                    JoinCode = hostSession.Code,
                    Message = $"Relay Host started! Share Join Code: {hostSession.Code}"
                };
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD] Relay Host failed: {ex.Message}");
                return new RelayConnectResult
                {
                    Success = false,
                    Message = $"Relay unavailable ({ex.Message}). Tip: Link UGS Project ID or test immediately using Host/Join LAN."
                };
            }
#else
            await Task.CompletedTask;
            return new RelayConnectResult
            {
                Success = false,
                Message = "Install com.unity.services.multiplayer & com.unity.services.authentication to enable Unity Relay, or use Local/LAN mode."
            };
#endif
        }

        public async Task<RelayConnectResult> JoinRelaySessionAsync(string joinCode)
        {
            if (string.IsNullOrWhiteSpace(joinCode))
            {
                return new RelayConnectResult
                {
                    Success = false,
                    Message = "Please enter a valid Relay Join Code."
                };
            }

#if FAKEWORLD_UGS_MULTIPLAYER && FAKEWORLD_UGS_AUTH
            try
            {
                bool signedIn = await EnsureServicesInitializedAsync();
                if (!signedIn)
                {
                    return new RelayConnectResult
                    {
                        Success = false,
                        Message = "Unity Services not linked. Use Local/LAN Join or link a UGS Project ID."
                    };
                }

                string cleanCode = joinCode.Trim().ToUpperInvariant();
                _activeSession = await MultiplayerService.Instance.JoinSessionByCodeAsync(cleanCode);
                return new RelayConnectResult
                {
                    Success = true,
                    JoinCode = cleanCode,
                    Message = $"Joined Relay session {cleanCode}!"
                };
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD] Relay Join failed: {ex.Message}");
                return new RelayConnectResult
                {
                    Success = false,
                    Message = $"Could not join Relay code '{joinCode}': {ex.Message}"
                };
            }
#else
            await Task.CompletedTask;
            return new RelayConnectResult
            {
                Success = false,
                Message = "Unity Multiplayer Services package is not installed."
            };
#endif
        }

        public async Task LeaveRelaySessionAsync()
        {
#if FAKEWORLD_UGS_MULTIPLAYER
            if (_activeSession == null)
            {
                return;
            }

            try
            {
                await _activeSession.LeaveAsync();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD] Error leaving Relay session: {ex.Message}");
            }
            finally
            {
                _activeSession = null;
            }
#else
            await Task.CompletedTask;
#endif
        }

#if FAKEWORLD_UGS_AUTH
        private async Task<bool> EnsureServicesInitializedAsync()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
            {
                await UnityServices.InitializeAsync();
            }

            if (!AuthenticationService.Instance.IsSignedIn)
            {
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
            }

            return AuthenticationService.Instance.IsSignedIn;
        }
#endif
    }
}
