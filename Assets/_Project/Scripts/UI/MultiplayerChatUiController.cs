using System.Collections.Generic;
using FakeWorld.Core;
using FakeWorld.Networking;
using UnityEngine;
using UnityEngine.UI;
#if FAKEWORLD_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace FakeWorld.UI
{
    /// <summary>
    /// Live public chat overlay and multiplayer connection status bar for the two-player NGO prototype.
    /// </summary>
    public sealed class MultiplayerChatUiController : MonoBehaviour
    {
        public bool IsTypingChat => _chatInput != null && _chatInput.isFocused;

        private Text _statusLabel;
        private Text _chatLogText;
        private InputField _chatInput;
        private GameObject _inputBar;
        private bool _chatInputOpen;
        private readonly Queue<string> _lines = new Queue<string>();
        private const int MaxLines = 7;

        public void Initialize(Transform parentCanvas)
        {
            BuildUi(parentCanvas);

            NetworkPlayerAvatar.OnChatMessageReceived += HandleChatReceived;
            if (FakeWorldNetworkManager.Instance != null)
            {
                FakeWorldNetworkManager.Instance.OnStatusChanged += HandleStatusChanged;
                FakeWorldNetworkManager.Instance.OnLocalChatFallback += HandleChatReceived;
                HandleStatusChanged(FakeWorldNetworkManager.Instance.StatusMessage);
            }

            AppendLine("SYSTEM", "Welcome to FAKEWORLD Hanoi! Press [T] to chat, [1-3] for emotes, [M] for World Map.", true);
        }

        private void OnDestroy()
        {
            NetworkPlayerAvatar.OnChatMessageReceived -= HandleChatReceived;
            if (FakeWorldNetworkManager.Instance != null)
            {
                FakeWorldNetworkManager.Instance.OnStatusChanged -= HandleStatusChanged;
                FakeWorldNetworkManager.Instance.OnLocalChatFallback -= HandleChatReceived;
            }
        }

        public void ToggleChatInput()
        {
            if (_chatInputOpen)
            {
                SubmitAndClose();
            }
            else
            {
                OpenChatInput();
            }
        }

        public void OpenChatInput()
        {
            if (_chatInputOpen || _inputBar == null)
            {
                return;
            }

            _chatInputOpen = true;
            _inputBar.SetActive(true);
            FakeWorldGameManager.Instance?.PushUiModal();
            _chatInput.text = string.Empty;
            _chatInput.Select();
            _chatInput.ActivateInputField();
        }

        public void CloseChatInput()
        {
            if (!_chatInputOpen || _inputBar == null)
            {
                return;
            }

            _chatInputOpen = false;
            _inputBar.SetActive(false);
            FakeWorldGameManager.Instance?.PopUiModal();
        }

        private void SubmitAndClose()
        {
            if (_chatInput != null && !string.IsNullOrWhiteSpace(_chatInput.text))
            {
                FakeWorldNetworkManager.Instance?.SendPublicChat(_chatInput.text);
                _chatInput.text = string.Empty;
            }

            CloseChatInput();
        }

        private void BuildUi(Transform parentCanvas)
        {
            RectTransform container = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "MultiplayerChatBox",
                new Color(0.06f, 0.09f, 0.16f, 0.72f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(24f, 118f),
                new Vector2(520f, 240f));

            // Network status header
            RectTransform statusBar = UiBuilderUtility.CreatePanel(
                container,
                "StatusBar",
                new Color(0.12f, 0.24f, 0.40f, 0.92f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 34f));

            _statusLabel = UiBuilderUtility.CreateText(statusBar, "StatusLabel", "Solo Mode", 16, new Color(0.68f, 0.94f, 1.0f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _statusLabel.rectTransform.offsetMin = new Vector2(12f, 0f);
            _statusLabel.rectTransform.offsetMax = new Vector2(-12f, 0f);

            // Chat log area
            RectTransform logArea = UiBuilderUtility.CreatePanel(
                container,
                "LogArea",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0.24f),
                new Vector2(1f, 0.85f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            logArea.offsetMin = new Vector2(12f, 4f);
            logArea.offsetMax = new Vector2(-12f, -4f);

            _chatLogText = UiBuilderUtility.CreateText(logArea, "ChatLog", string.Empty, 17, Color.white, TextAnchor.LowerLeft);
            _chatLogText.supportRichText = true;

            // Input bar
            RectTransform inputRow = UiBuilderUtility.CreatePanel(
                container,
                "InputBar",
                new Color(0.10f, 0.14f, 0.22f, 0.96f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 6f),
                new Vector2(-16f, 44f));

            UiBuilderUtility.AddHorizontalLayout(inputRow.gameObject, 8f, 4);
            _chatInput = UiBuilderUtility.CreateInputField(inputRow, "ChatInputField", "Type a message...", string.Empty, 18, 36f);
            _chatInput.onEndEdit.AddListener(_ =>
            {
                bool submitPressed = false;
#if FAKEWORLD_INPUT_SYSTEM
                if (Keyboard.current != null)
                {
                    submitPressed = Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame;
                }
#else
                submitPressed = UnityEngine.Input.GetKeyDown(KeyCode.Return) || UnityEngine.Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
                if (_chatInputOpen && submitPressed)
                {
                    SubmitAndClose();
                }
            });

            Button sendBtn = UiBuilderUtility.CreateButton(inputRow, "SendBtn", "Send", new Color(0.20f, 0.66f, 0.94f), Color.white, 17, SubmitAndClose, 36f);
            LayoutElement sendLe = sendBtn.GetComponent<LayoutElement>();
            sendLe.preferredWidth = 96f;
            sendLe.flexibleWidth = 0f;

            _inputBar = inputRow.gameObject;
            _inputBar.SetActive(false);
        }

        private void HandleStatusChanged(string status)
        {
            if (_statusLabel != null)
            {
                _statusLabel.text = status;
            }
        }

        private void HandleChatReceived(string sender, string message, bool isSystem)
        {
            AppendLine(sender, message, isSystem);
        }

        private void AppendLine(string sender, string message, bool isSystem)
        {
            string formatted = isSystem
                ? $"<color=#FFD166>[{sender}] {message}</color>"
                : $"<color=#70D6FF><b>{sender}:</b></color> {message}";

            _lines.Enqueue(formatted);
            while (_lines.Count > MaxLines)
            {
                _lines.Dequeue();
            }

            if (_chatLogText != null)
            {
                _chatLogText.text = string.Join("\n", _lines);
            }
        }
    }
}
