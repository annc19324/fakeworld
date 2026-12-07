using System;
using System.Collections.Generic;
using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Input;
using FakeWorld.Player;
using FakeWorld.Quests;
using UnityEngine;
#if FAKEWORLD_NGO
using Unity.Collections;
using Unity.Netcode;
#endif

namespace FakeWorld.Networking
{
    /// <summary>
    /// Synchronized multiplayer player avatar built on Unity Netcode for GameObjects.
    /// Syncs position/rotation (via OwnerNetworkTransform), display name, outfit color,
    /// locomotion animation, emotes, and server-moderated public chat across connected players.
    /// </summary>
#if FAKEWORLD_NGO
    [RequireComponent(typeof(NetworkObject))]
    [RequireComponent(typeof(OwnerNetworkTransform))]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(ThirdPersonPlayerController))]
    [RequireComponent(typeof(ProceduralCharacterAnimator))]
    [RequireComponent(typeof(PlayerInteractionScanner))]
    public sealed class NetworkPlayerAvatar : NetworkBehaviour
    {
        public static NetworkPlayerAvatar LocalOwnedAvatar { get; private set; }
        public static event Action<string, string, bool> OnChatMessageReceived;
        public static event Action<NetworkPlayerAvatar> OnLocalPlayerReady;

        private static readonly string[] BlockedWords = { "spamlink", "badword", "scamcoin" };

        private readonly NetworkVariable<FixedString64Bytes> _displayName = new NetworkVariable<FixedString64Bytes>(
            "Explorer",
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<Color> _outfitColor = new NetworkVariable<Color>(
            new Color(0.22f, 0.71f, 1.0f),
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server);

        private readonly NetworkVariable<float> _moveSpeed = new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        private readonly NetworkVariable<bool> _grounded = new NetworkVariable<bool>(
            true,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        private readonly NetworkVariable<int> _activeEmote = new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

        private CharacterVisualRig _rig;
        private ThirdPersonPlayerController _controller;
        private ProceduralCharacterAnimator _animator;
        private PlayerInteractionScanner _scanner;
        private CharacterController _cc;
        private float _lastServerChatTime = -10f;

        public string CurrentDisplayName => _displayName.Value.ToString();

        private void Awake()
        {
            _controller = GetComponent<ThirdPersonPlayerController>();
            _animator = GetComponent<ProceduralCharacterAnimator>();
            _scanner = GetComponent<PlayerInteractionScanner>();
            _cc = GetComponent<CharacterController>();
        }

        public override void OnNetworkSpawn()
        {
            EnsureVisualAvatar();

            _displayName.OnValueChanged += HandleNameChanged;
            _outfitColor.OnValueChanged += HandleColorChanged;
            _activeEmote.OnValueChanged += HandleEmoteChanged;

            ApplyVisualMetadata(_displayName.Value.ToString(), _outfitColor.Value);

            if (IsOwner)
            {
                LocalOwnedAvatar = this;
                SetupAsLocalOwner();
            }
            else
            {
                SetupAsRemotePeer();
            }
        }

        public override void OnNetworkDespawn()
        {
            _displayName.OnValueChanged -= HandleNameChanged;
            _outfitColor.OnValueChanged -= HandleColorChanged;
            _activeEmote.OnValueChanged -= HandleEmoteChanged;

            if (_controller != null)
            {
                _controller.OnEmotePerformed -= HandleLocalEmotePerformed;
            }

            if (LocalOwnedAvatar == this)
            {
                LocalOwnedAvatar = null;
            }
        }

        private void Update()
        {
            if (!IsSpawned || _animator == null)
            {
                return;
            }

            if (IsOwner && _controller != null)
            {
                _moveSpeed.Value = _controller.CurrentSpeedNormalized;
                _grounded.Value = _controller.IsGrounded;
                if (_animator.ActiveEmoteId == 0 && _activeEmote.Value != 0)
                {
                    _activeEmote.Value = 0;
                }
            }
            else
            {
                _animator.MoveSpeedNormalized = _moveSpeed.Value;
                _animator.IsGrounded = _grounded.Value;
            }
        }

        /// <summary>
        /// Sends a chat message from the owning player to the server for anti-spam & moderation validation.
        /// </summary>
        public void SendChatMessage(string rawText)
        {
            if (!IsOwner || !IsSpawned || string.IsNullOrWhiteSpace(rawText))
            {
                return;
            }

            string trimmed = rawText.Trim();
            if (trimmed.Length > 110)
            {
                trimmed = trimmed.Substring(0, 110);
            }

            SubmitChatServerRpc(new FixedString128Bytes(trimmed));
        }

        private void SetupAsLocalOwner()
        {
            Vector3 spawnPos = FakeWorldNetworkManager.Instance != null
                ? FakeWorldNetworkManager.Instance.GetSpawnPointForClient(OwnerClientId)
                : new Vector3(-6.5f + (OwnerClientId % 2) * 3.2f, 0.1f, -18.5f);

            if (_controller != null)
            {
                _controller.ControlEnabled = true;
                _controller.TeleportTo(spawnPos, OwnerClientId == 0 ? 0f : -12f);
                _controller.OnEmotePerformed -= HandleLocalEmotePerformed;
                _controller.OnEmotePerformed += HandleLocalEmotePerformed;
            }

            if (_scanner != null)
            {
                _scanner.enabled = true;
            }

            PlayerInputReader input = FindFirstObjectByType<PlayerInputReader>();
            ThirdPersonCameraController cam = FindFirstObjectByType<ThirdPersonCameraController>();
            if (_controller != null)
            {
                _controller.Initialize(input, cam != null ? cam.transform : Camera.main?.transform);
            }
            if (_scanner != null)
            {
                _scanner.Initialize(input);
            }
            if (cam != null)
            {
                cam.Initialize(transform, input, OwnerClientId == 0 ? 12f : -12f);
            }

            SubmitProfileServerRpc(new FixedString64Bytes(GameSessionConfig.PlayerDisplayName), GameSessionConfig.PlayerOutfitColor);
            OnLocalPlayerReady?.Invoke(this);
        }

        private void SetupAsRemotePeer()
        {
            if (_controller != null)
            {
                _controller.ControlEnabled = false;
                _controller.enabled = false;
            }

            if (_scanner != null)
            {
                _scanner.enabled = false;
            }

            if (_cc != null)
            {
                _cc.enabled = false;
            }
        }

        private void EnsureVisualAvatar()
        {
            _rig = GetComponent<CharacterVisualRig>();
            if (_rig == null || _rig.VisualRoot == null)
            {
                NpcAppearanceData appearance = new NpcAppearanceData
                {
                    topColorHex = "#" + ColorUtility.ToHtmlStringRGB(_outfitColor.Value),
                    bottomColorHex = "#29354D",
                    accentColorHex = "#FFD166",
                    headwear = "None",
                    hasSunglasses = false,
                    heldProp = "None"
                };

                _rig = StylizedCharacterMeshBuilder.BuildAvatar(
                    transform,
                    appearance,
                    _displayName.Value.ToString(),
                    IsOwner ? new Color(0.55f, 0.95f, 1.0f) : new Color(1.0f, 0.92f, 0.55f),
                    addBackpack: true);
            }

            if (_animator != null)
            {
                _animator.BindRig(_rig);
            }
        }

        private void HandleNameChanged(FixedString64Bytes previous, FixedString64Bytes current)
        {
            ApplyVisualMetadata(current.ToString(), _outfitColor.Value);
        }

        private void HandleColorChanged(Color previous, Color current)
        {
            ApplyVisualMetadata(_displayName.Value.ToString(), current);
        }

        private void HandleEmoteChanged(int previous, int current)
        {
            if (!IsOwner && _animator != null)
            {
                _animator.SetNetworkEmote(current);
            }
        }

        private void HandleLocalEmotePerformed(int emoteId, Vector3 position)
        {
            if (IsOwner && IsSpawned)
            {
                _activeEmote.Value = emoteId;
            }

            QuestManager.Instance?.NotifyPlayerEmote(emoteId, position);
        }

        private void ApplyVisualMetadata(string playerName, Color outfitColor)
        {
            if (_rig == null)
            {
                return;
            }

            Color labelColor = IsOwner ? new Color(0.55f, 0.96f, 1.0f) : new Color(1.0f, 0.92f, 0.50f);
            string tag = IsOwner ? $"{playerName} (You)" : playerName;
            _rig.SetOverheadText(tag, labelColor);
            _rig.SetOutfitColor(outfitColor);
        }

        [ServerRpc]
        private void SubmitProfileServerRpc(FixedString64Bytes requestedName, Color requestedColor)
        {
            string clean = SanitizeText(requestedName.ToString(), 20);
            if (string.IsNullOrWhiteSpace(clean))
            {
                clean = $"Player {OwnerClientId + 1}";
            }

            _displayName.Value = new FixedString64Bytes(clean);
            _outfitColor.Value = requestedColor;
            BroadcastChatClientRpc(new FixedString64Bytes("SYSTEM"), new FixedString128Bytes($"{clean} joined Hanoi Old Quarter!"), true);
        }

        [ServerRpc]
        private void SubmitChatServerRpc(FixedString128Bytes rawMessage)
        {
            // Basic server-authoritative anti-spam rate limiting
            if (Time.unscaledTime - _lastServerChatTime < 1.1f)
            {
                return;
            }

            _lastServerChatTime = Time.unscaledTime;
            string clean = SanitizeText(rawMessage.ToString(), 110);
            if (string.IsNullOrWhiteSpace(clean))
            {
                return;
            }

            BroadcastChatClientRpc(_displayName.Value, new FixedString128Bytes(clean), false);
        }

        [ClientRpc]
        private void BroadcastChatClientRpc(FixedString64Bytes sender, FixedString128Bytes message, bool isSystem)
        {
            OnChatMessageReceived?.Invoke(sender.ToString(), message.ToString(), isSystem);
        }

        private static string SanitizeText(string input, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return string.Empty;
            }

            string clean = input.Replace("\n", " ").Replace("\r", " ").Trim();
            if (clean.Length > maxLen)
            {
                clean = clean.Substring(0, maxLen);
            }

            for (int i = 0; i < BlockedWords.Length; i++)
            {
                string word = BlockedWords[i];
                if (clean.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    clean = ReplaceCaseInsensitive(clean, word, "***");
                }
            }

            return clean;
        }

        private static string ReplaceCaseInsensitive(string source, string find, string replacement)
        {
            int idx = source.IndexOf(find, StringComparison.OrdinalIgnoreCase);
            while (idx >= 0)
            {
                source = source.Remove(idx, find.Length).Insert(idx, replacement);
                idx = source.IndexOf(find, idx + replacement.Length, StringComparison.OrdinalIgnoreCase);
            }

            return source;
        }
    }
#else
    public sealed class NetworkPlayerAvatar : MonoBehaviour
    {
        public static NetworkPlayerAvatar LocalOwnedAvatar { get; private set; }
        public static event Action<string, string, bool> OnChatMessageReceived;
        public static event Action<NetworkPlayerAvatar> OnLocalPlayerReady;
        public string CurrentDisplayName => GameSessionConfig.PlayerDisplayName;
        public void SendChatMessage(string rawText) => OnChatMessageReceived?.Invoke(CurrentDisplayName, rawText, false);
    }
#endif
}
