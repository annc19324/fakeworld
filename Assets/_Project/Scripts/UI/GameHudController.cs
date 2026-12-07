using System.Collections.Generic;
using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Dialogue;
using FakeWorld.Input;
using FakeWorld.Networking;
using FakeWorld.NPC;
using FakeWorld.Player;
using FakeWorld.Quests;
using FakeWorld.World;
using UnityEngine;
using UnityEngine.UI;

namespace FakeWorld.UI
{
    /// <summary>
    /// Responsive in-game HUD for Windows PC and Android:
    /// Player stats card, live 2D mini-map radar, quest tracker, interaction prompt, emote bar,
    /// notifications, 6-city World Map modal, Pause/Settings/Multiplayer modal, and Android Touch controls.
    /// </summary>
    public sealed class GameHudController : MonoBehaviour
    {
        private PlayerInputReader _input;
        private Transform _localPlayer;
        private ThirdPersonPlayerController _localPlayerController;
        private PlayerInteractionScanner _localScanner;
        private MultiplayerChatUiController _chatUi;
        private RuntimeNpcAdminUi _adminUi;

        // Top-left player card
        private Text _playerNameText;
        private Text _levelCoinsText;
        private RectTransform _xpFillRect;
        private Text _clockText;

        // Top-right quest tracker & mini-map
        private Text _questTrackerText;
        private RectTransform _minimapArea;
        private RectTransform _playerDot;
        private readonly Dictionary<string, RectTransform> _npcMinimapDots = new Dictionary<string, RectTransform>();

        // Interaction prompt & notifications
        private GameObject _interactPromptRoot;
        private Text _interactPromptText;
        private GameObject _toastRoot;
        private Image _toastBg;
        private Text _toastText;
        private float _toastTimer;

        // Modals & touch controls
        private GameObject _worldMapModal;
        private Text _worldMapDetailText;
        private GameObject _pauseModal;
        private GameObject _touchControlsRoot;
        private Text _touchToggleLabel;
        private Text _shadowToggleLabel;
        private Text _daySpeedLabel;
        private Text _sensLabel;

        private const float WorldHalfExtentForMap = 36f;

        public void Initialize(
            Transform parentCanvas,
            PlayerInputReader input,
            MultiplayerChatUiController chatUi,
            RuntimeNpcAdminUi adminUi)
        {
            _input = input;
            _chatUi = chatUi;
            _adminUi = adminUi;

            BuildPlayerCard(parentCanvas);
            BuildMinimapAndQuestTracker(parentCanvas);
            BuildInteractionPrompt(parentCanvas);
            BuildBottomActionBar(parentCanvas);
            BuildToastBanner(parentCanvas);
            BuildTouchControlsOverlay(parentCanvas);
            BuildWorldMapModal(parentCanvas);
            BuildPauseAndSettingsModal(parentCanvas);

            if (FakeWorldGameManager.Instance != null)
            {
                FakeWorldGameManager.Instance.OnProgressChanged += RefreshProgressUi;
                FakeWorldGameManager.Instance.OnNotification += ShowToast;
                RefreshProgressUi(FakeWorldGameManager.Instance.Progress);
            }

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.OnQuestStateChanged += RefreshQuestTracker;
                RefreshQuestTracker();
            }

            if (NpcManager.Instance != null)
            {
                NpcManager.Instance.OnNpcCatalogChanged += RebuildMinimapNpcDots;
                RebuildMinimapNpcDots();
            }

            ApplyTouchControlsVisibility();
        }

        private void OnDestroy()
        {
            if (FakeWorldGameManager.Instance != null)
            {
                FakeWorldGameManager.Instance.OnProgressChanged -= RefreshProgressUi;
                FakeWorldGameManager.Instance.OnNotification -= ShowToast;
            }

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.OnQuestStateChanged -= RefreshQuestTracker;
            }

            if (NpcManager.Instance != null)
            {
                NpcManager.Instance.OnNpcCatalogChanged -= RebuildMinimapNpcDots;
            }

            if (_localScanner != null)
            {
                _localScanner.OnTargetChanged -= HandleInteractionTargetChanged;
            }
        }

        public void BindLocalPlayer(Transform playerTransform, ThirdPersonPlayerController controller, PlayerInteractionScanner scanner)
        {
            if (_localScanner != null)
            {
                _localScanner.OnTargetChanged -= HandleInteractionTargetChanged;
            }

            _localPlayer = playerTransform;
            _localPlayerController = controller;
            _localScanner = scanner;

            if (_localScanner != null)
            {
                _localScanner.OnTargetChanged += HandleInteractionTargetChanged;
                HandleInteractionTargetChanged(_localScanner.CurrentTarget);
            }

            _adminUi?.BindLocalPlayer(playerTransform);
        }

        private void Update()
        {
            UpdateClockAndMinimap();
            UpdateToastTimer();
            HandleHotkeys();
        }

        private void HandleHotkeys()
        {
            if (_input == null)
            {
                return;
            }

            if (_chatUi != null && _chatUi.IsTypingChat)
            {
                if (_input.ConsumePauseToggle())
                {
                    _chatUi.CloseChatInput();
                }
                return;
            }

            if (_input.ConsumeAdminToggle())
            {
                _adminUi?.Toggle();
                return;
            }

            if (_input.ConsumePauseToggle())
            {
                if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueOpen)
                {
                    DialogueManager.Instance.CloseDialogue();
                }
                else if (_adminUi != null && _adminUi.IsOpen)
                {
                    _adminUi.Close();
                }
                else if (_worldMapModal != null && _worldMapModal.activeSelf)
                {
                    SetWorldMapOpen(false);
                }
                else
                {
                    SetPauseOpen(_pauseModal == null || !_pauseModal.activeSelf);
                }
                return;
            }

            if (_input.ConsumeMapToggle())
            {
                if ((DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueOpen) &&
                    (_pauseModal == null || !_pauseModal.activeSelf) &&
                    (_adminUi == null || !_adminUi.IsOpen))
                {
                    SetWorldMapOpen(_worldMapModal == null || !_worldMapModal.activeSelf);
                }
                return;
            }

            if (_input.ConsumeChatToggle())
            {
                if ((DialogueManager.Instance == null || !DialogueManager.Instance.IsDialogueOpen) &&
                    (_pauseModal == null || !_pauseModal.activeSelf) &&
                    (_worldMapModal == null || !_worldMapModal.activeSelf) &&
                    (_adminUi == null || !_adminUi.IsOpen))
                {
                    _chatUi?.ToggleChatInput();
                }
            }
        }

        private void BuildPlayerCard(Transform parentCanvas)
        {
            RectTransform card = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "PlayerStatsCard",
                new Color(0.07f, 0.11f, 0.19f, 0.86f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(22f, -20f),
                new Vector2(390f, 128f));

            UiBuilderUtility.CreatePanel(card, "TopAccent", new Color(0.24f, 0.74f, 0.98f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 5f));

            _playerNameText = UiBuilderUtility.CreateText(card, "PlayerName", "Explorer", 24, Color.white, TextAnchor.UpperLeft, FontStyle.Bold);
            _playerNameText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _playerNameText.rectTransform.offsetMax = new Vector2(-120f, -12f);

            _clockText = UiBuilderUtility.CreateText(card, "Clock", "10:30 AM", 19, new Color(1.0f, 0.86f, 0.36f), TextAnchor.UpperRight, FontStyle.Bold);
            _clockText.rectTransform.offsetMin = new Vector2(0f, 0f);
            _clockText.rectTransform.offsetMax = new Vector2(-14f, -14f);

            _levelCoinsText = UiBuilderUtility.CreateText(card, "LevelCoins", "Lv. 1  |  250 Coins  |  Hanoi", 18, new Color(0.76f, 0.90f, 1.0f), TextAnchor.MiddleLeft);
            _levelCoinsText.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            _levelCoinsText.rectTransform.anchorMax = new Vector2(1f, 0.68f);
            _levelCoinsText.rectTransform.offsetMin = new Vector2(16f, 0f);
            _levelCoinsText.rectTransform.offsetMax = new Vector2(-14f, 0f);

            // XP Bar
            RectTransform xpBg = UiBuilderUtility.CreatePanel(card, "XpBarBg", new Color(0.16f, 0.21f, 0.32f, 1f),
                new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(-32f, 16f));
            _xpFillRect = UiBuilderUtility.CreatePanel(xpBg, "XpFill", new Color(0.24f, 0.84f, 0.56f, 1f),
                new Vector2(0f, 0f), new Vector2(0.1f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        }

        private void BuildMinimapAndQuestTracker(Transform parentCanvas)
        {
            // Mini-map container (Top Right)
            RectTransform mapFrame = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "MinimapFrame",
                new Color(0.07f, 0.11f, 0.19f, 0.88f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-22f, -20f),
                new Vector2(226f, 248f));

            Text mapTitle = UiBuilderUtility.CreateText(mapFrame, "MapTitle", "HANOI OLD QUARTER", 15, new Color(1f, 0.86f, 0.36f), TextAnchor.UpperCenter, FontStyle.Bold);
            mapTitle.rectTransform.offsetMax = new Vector2(0f, -6f);

            _minimapArea = UiBuilderUtility.CreatePanel(
                mapFrame,
                "MinimapCanvas",
                new Color(0.32f, 0.44f, 0.34f, 1f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 12f),
                new Vector2(202f, 202f));

            // Stylized road ring & Hoan Kiem emerald lake shapes on mini-map
            UiBuilderUtility.CreatePanel(_minimapArea, "RoadRing", new Color(0.22f, 0.25f, 0.30f, 1f),
                new Vector2(0.22f, 0.22f), new Vector2(0.78f, 0.78f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiBuilderUtility.CreatePanel(_minimapArea, "ParkInner", new Color(0.78f, 0.74f, 0.64f, 1f),
                new Vector2(0.30f, 0.30f), new Vector2(0.70f, 0.70f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            UiBuilderUtility.CreatePanel(_minimapArea, "HoanKiemLake", new Color(0.11f, 0.68f, 0.62f, 1f),
                new Vector2(0.38f, 0.41f), new Vector2(0.62f, 0.59f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

            _playerDot = UiBuilderUtility.CreatePanel(_minimapArea, "PlayerDot", new Color(0.30f, 0.92f, 1.0f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(11f, 11f));

            // Quest tracker box beneath mini-map
            RectTransform questBox = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "QuestTrackerCard",
                new Color(0.07f, 0.11f, 0.19f, 0.84f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 1f),
                new Vector2(-22f, -280f),
                new Vector2(360f, 230f));

            UiBuilderUtility.CreatePanel(questBox, "QuestAccent", new Color(1f, 0.74f, 0.22f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 4f));

            _questTrackerText = UiBuilderUtility.CreateText(questBox, "QuestText", "Loading quests...", 17, Color.white, TextAnchor.UpperLeft);
            _questTrackerText.supportRichText = true;
            _questTrackerText.rectTransform.offsetMin = new Vector2(14f, 10f);
            _questTrackerText.rectTransform.offsetMax = new Vector2(-14f, -12f);
        }

        private void BuildInteractionPrompt(Transform parentCanvas)
        {
            RectTransform pill = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "InteractPromptPill",
                new Color(0.08f, 0.14f, 0.25f, 0.94f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 104f),
                new Vector2(480f, 54f));

            UiBuilderUtility.CreatePanel(pill, "LeftGlow", new Color(1f, 0.82f, 0.28f, 1f),
                new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(6f, 0f));

            _interactPromptText = UiBuilderUtility.CreateText(pill, "PromptText", "[E] Talk", 21, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _interactPromptRoot = pill.gameObject;
            _interactPromptRoot.SetActive(false);
        }

        private void BuildBottomActionBar(Transform parentCanvas)
        {
            RectTransform bar = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "BottomQuickBar",
                new Color(0.06f, 0.09f, 0.16f, 0.84f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 20f),
                new Vector2(880f, 64f));

            UiBuilderUtility.AddHorizontalLayout(bar.gameObject, 8f, 8);
            UiBuilderUtility.CreateButton(bar, "WaveBtn", "[1] Wave", new Color(0.20f, 0.58f, 0.88f), Color.white, 17, () => TriggerPlayerEmote(1), 46f);
            UiBuilderUtility.CreateButton(bar, "CheerBtn", "[2] Cheer", new Color(0.24f, 0.72f, 0.52f), Color.white, 17, () => TriggerPlayerEmote(2), 46f);
            UiBuilderUtility.CreateButton(bar, "DanceBtn", "[3] Dance", new Color(0.76f, 0.42f, 0.88f), Color.white, 17, () => TriggerPlayerEmote(3), 46f);
            UiBuilderUtility.CreateButton(bar, "MapBtn", "[M] Map", new Color(0.92f, 0.58f, 0.18f), Color.white, 17, () => SetWorldMapOpen(true), 46f);
            UiBuilderUtility.CreateButton(bar, "ChatBtn", "[T] Chat", new Color(0.22f, 0.52f, 0.76f), Color.white, 17, () => _chatUi?.ToggleChatInput(), 46f);
            UiBuilderUtility.CreateButton(bar, "AdminBtn", "[F9] NPCs", new Color(0.45f, 0.36f, 0.72f), Color.white, 17, () => _adminUi?.Toggle(), 46f);
            UiBuilderUtility.CreateButton(bar, "MenuBtn", "[Esc] Menu", new Color(0.32f, 0.36f, 0.46f), Color.white, 17, () => SetPauseOpen(true), 46f);
        }

        private void BuildToastBanner(Transform parentCanvas)
        {
            RectTransform toast = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "NotificationToast",
                new Color(0.16f, 0.72f, 0.48f, 0.94f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -26f),
                new Vector2(640f, 54f));

            _toastBg = toast.GetComponent<Image>();
            _toastText = UiBuilderUtility.CreateText(toast, "ToastText", string.Empty, 21, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            _toastRoot = toast.gameObject;
            _toastRoot.SetActive(false);
        }

        private void BuildTouchControlsOverlay(Transform parentCanvas)
        {
            RectTransform touchLayer = UiBuilderUtility.CreateStretchedPanel(parentCanvas, "AndroidTouchControls", new Color(0, 0, 0, 0));
            touchLayer.GetComponent<Image>().raycastTarget = false;
            _touchControlsRoot = touchLayer.gameObject;

            // Right-half invisible touch-look surface
            RectTransform lookPad = UiBuilderUtility.CreatePanel(
                touchLayer,
                "TouchLookPad",
                new Color(0, 0, 0, 0),
                new Vector2(0.48f, 0.22f),
                new Vector2(1f, 0.78f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            TouchLookPadWidget lookWidget = lookPad.gameObject.AddComponent<TouchLookPadWidget>();
            lookWidget.OnLookDelta += delta => _input?.AddVirtualLook(delta);

            // Bottom-left virtual joystick
            RectTransform joyBg = UiBuilderUtility.CreatePanel(
                touchLayer,
                "VirtualJoystickBg",
                new Color(0.12f, 0.16f, 0.25f, 0.55f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(56f, 380f),
                new Vector2(170f, 170f));

            RectTransform joyHandle = UiBuilderUtility.CreatePanel(
                joyBg,
                "VirtualJoystickHandle",
                new Color(0.32f, 0.80f, 1.0f, 0.86f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(72f, 72f));

            VirtualJoystickWidget joystick = joyBg.gameObject.AddComponent<VirtualJoystickWidget>();
            joystick.Initialize(joyBg, joyHandle, 62f);
            joystick.OnValueChanged += axis => _input?.SetVirtualMove(axis);

            // Bottom-right Android action buttons (Jump, Interact, Sprint)
            RectTransform actionCol = UiBuilderUtility.CreatePanel(
                touchLayer,
                "TouchActionButtons",
                new Color(0, 0, 0, 0),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-36f, 118f),
                new Vector2(160f, 240f));
            actionCol.GetComponent<Image>().raycastTarget = false;
            UiBuilderUtility.AddVerticalLayout(actionCol.gameObject, 12f, 4);

            UiBuilderUtility.CreateButton(actionCol, "TouchInteractBtn", "TALK / ACT", new Color(0.95f, 0.65f, 0.18f, 0.90f), Color.white, 20, () => _input?.TriggerVirtualInteract(), 66f);
            UiBuilderUtility.CreateButton(actionCol, "TouchJumpBtn", "JUMP", new Color(0.22f, 0.72f, 0.96f, 0.90f), Color.white, 20, () => _input?.TriggerVirtualJump(), 66f);
            UiBuilderUtility.CreateButton(actionCol, "TouchSprintBtn", "SPRINT", new Color(0.26f, 0.76f, 0.52f, 0.90f), Color.white, 20, ToggleVirtualSprint, 58f);
        }

        private bool _virtualSprintState;
        private void ToggleVirtualSprint()
        {
            _virtualSprintState = !_virtualSprintState;
            _input?.SetVirtualSprint(_virtualSprintState);
        }

        private void BuildWorldMapModal(Transform parentCanvas)
        {
            RectTransform overlay = UiBuilderUtility.CreateStretchedPanel(parentCanvas, "WorldMapOverlay", new Color(0.03f, 0.05f, 0.10f, 0.84f));
            _worldMapModal = overlay.gameObject;

            RectTransform win = UiBuilderUtility.CreatePanel(
                overlay,
                "WorldMapWindow",
                new Color(0.08f, 0.12f, 0.21f, 0.98f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(1180f, 700f));

            RectTransform header = UiBuilderUtility.CreatePanel(win, "Header", new Color(0.14f, 0.22f, 0.36f, 1f),
                new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(0f, 64f));

            Text title = UiBuilderUtility.CreateText(header, "Title", "FAKEWORLD - VIETNAM OPEN WORLD MAP (6 CITIES)", 25, new Color(1f, 0.86f, 0.34f), TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(22f, 0f);

            Button closeBtn = UiBuilderUtility.CreateButton(header, "CloseMapBtn", "Close (M)", new Color(0.84f, 0.28f, 0.28f), Color.white, 19, () => SetWorldMapOpen(false), 42f);
            RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-14f, 0f);
            closeRt.sizeDelta = new Vector2(130f, 42f);

            // Stylized Vietnam sea & city nodes on left
            RectTransform mapCanvas = UiBuilderUtility.CreatePanel(win, "VietnamMapCanvas", new Color(0.11f, 0.34f, 0.48f, 1f),
                new Vector2(0f, 0f), new Vector2(0.55f, 1f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
            mapCanvas.offsetMin = new Vector2(20f, 20f);
            mapCanvas.offsetMax = new Vector2(-10f, -80f);

            // Right details panel
            RectTransform detailPanel = UiBuilderUtility.CreatePanel(win, "CityDetailPanel", new Color(0.10f, 0.15f, 0.25f, 0.96f),
                new Vector2(0.56f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), Vector2.zero, Vector2.zero);
            detailPanel.offsetMin = new Vector2(10f, 20f);
            detailPanel.offsetMax = new Vector2(-20f, -80f);

            _worldMapDetailText = UiBuilderUtility.CreateText(detailPanel, "CityDetail", string.Empty, 19, Color.white, TextAnchor.UpperLeft);
            _worldMapDetailText.supportRichText = true;
            _worldMapDetailText.rectTransform.offsetMin = new Vector2(20f, 20f);
            _worldMapDetailText.rectTransform.offsetMax = new Vector2(-20f, -20f);

            CityCatalog catalog = ConfigRepository.GetCities();
            if (catalog != null && catalog.cities != null)
            {
                for (int i = 0; i < catalog.cities.Count; i++)
                {
                    CityData city = catalog.cities[i];
                    Color col = StylizedMaterialFactory.ParseHex(city.themeColorHex, new Color(0.28f, 0.68f, 0.92f));
                    string tag = city.isPlayable ? "[ACTIVE] " : $"[Phase {city.releasePhase}] ";

                    Button cityBtn = UiBuilderUtility.CreateButton(mapCanvas, $"City_{city.id}", tag + city.displayName.Split('-')[0].Trim(), col, Color.white, 17, () => ShowCityDetails(city), 44f);
                    RectTransform rt = cityBtn.GetComponent<RectTransform>();
                    Vector2 mp = city.mapPosition.ToVector2();
                    rt.anchorMin = mp;
                    rt.anchorMax = mp;
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    rt.sizeDelta = new Vector2(225f, 44f);

                    if (i == 0)
                    {
                        ShowCityDetails(city);
                    }
                }
            }

            _worldMapModal.SetActive(false);
        }

        private void ShowCityDetails(CityData city)
        {
            if (_worldMapDetailText == null || city == null)
            {
                return;
            }

            string status = city.isPlayable
                ? "<color=#4CE08A><b>PLAYABLE NOW (PHASE 1)</b></color>"
                : $"<color=#FFD166><b>PLANNED FOR PHASE {city.releasePhase} EXPANSION</b></color>";

            string landmarks = city.landmarks != null ? string.Join("\n  - ", city.landmarks) : string.Empty;
            string activities = city.activities != null ? string.Join("\n  - ", city.activities) : string.Empty;

            _worldMapDetailText.text =
                $"<size=26><b>{city.displayName}</b></size>\n" +
                $"<color=#8ED8FF>{city.regionLabel}</color>\n" +
                $"{status}\n\n" +
                $"{city.description}\n\n" +
                $"<color=#FFD166><b>Key Landmarks:</b></color>\n  - {landmarks}\n\n" +
                $"<color=#70D6FF><b>Local Activities:</b></color>\n  - {activities}";
        }

        private void BuildPauseAndSettingsModal(Transform parentCanvas)
        {
            RectTransform overlay = UiBuilderUtility.CreateStretchedPanel(parentCanvas, "PauseOverlay", new Color(0.03f, 0.05f, 0.10f, 0.80f));
            _pauseModal = overlay.gameObject;

            RectTransform win = UiBuilderUtility.CreatePanel(
                overlay,
                "PauseWindow",
                new Color(0.09f, 0.13f, 0.22f, 0.98f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(640f, 700f));

            UiBuilderUtility.AddVerticalLayout(win.gameObject, 12f, 24);

            RectTransform titleBox = UiBuilderUtility.CreatePanel(win, "TitleBox", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 50f));
            titleBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 50f;
            UiBuilderUtility.CreateText(titleBox, "Title", "FAKEWORLD - SETTINGS & SESSION MENU", 25, new Color(1f, 0.86f, 0.34f), TextAnchor.MiddleCenter, FontStyle.Bold);

            // Mouse sensitivity
            _sensLabel = CreateSettingLabel(win, $"Camera Sensitivity: {GameSessionConfig.MouseSensitivity:F2}x");
            UiBuilderUtility.CreateSlider(win, "SensSlider", 0.25f, 3.0f, GameSessionConfig.MouseSensitivity, v =>
            {
                GameSessionConfig.MouseSensitivity = v;
                _sensLabel.text = $"Camera Sensitivity: {v:F2}x";
            });

            // Day-night cycle speed
            _daySpeedLabel = CreateSettingLabel(win, $"Day/Night Speed: {GameSessionConfig.DayNightSpeedMultiplier:F1}x");
            UiBuilderUtility.CreateSlider(win, "DaySpeedSlider", 0.0f, 12.0f, GameSessionConfig.DayNightSpeedMultiplier, v =>
            {
                GameSessionConfig.DayNightSpeedMultiplier = v;
                _daySpeedLabel.text = $"Day/Night Speed: {v:F1}x";
            });

            // Quick time jump buttons
            RectTransform timeRow = UiBuilderUtility.CreatePanel(win, "TimeRow", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 44f));
            timeRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            UiBuilderUtility.AddHorizontalLayout(timeRow.gameObject, 8f, 0);
            UiBuilderUtility.CreateButton(timeRow, "MorningBtn", "Morning (09:00)", new Color(0.26f, 0.62f, 0.92f), Color.white, 16, () => DayNightCycleController.Instance?.SetHour(9f), 42f);
            UiBuilderUtility.CreateButton(timeRow, "SunsetBtn", "Sunset (17:45)", new Color(0.92f, 0.52f, 0.26f), Color.white, 16, () => DayNightCycleController.Instance?.SetHour(17.75f), 42f);
            UiBuilderUtility.CreateButton(timeRow, "NightBtn", "Lantern Night (21:00)", new Color(0.24f, 0.30f, 0.58f), Color.white, 16, () => DayNightCycleController.Instance?.SetHour(21f), 42f);

            // Shadows & Android Touch toggles
            Button shadowBtn = UiBuilderUtility.CreateButton(win, "ShadowToggle", string.Empty, new Color(0.20f, 0.30f, 0.46f), Color.white, 18, () =>
            {
                GameSessionConfig.HighQualityShadows = !GameSessionConfig.HighQualityShadows;
                DayNightCycleController.Instance?.ApplyShadowSetting();
                RefreshToggleLabels();
            }, 46f);
            _shadowToggleLabel = shadowBtn.GetComponentInChildren<Text>();

            Button touchBtn = UiBuilderUtility.CreateButton(win, "TouchToggle", string.Empty, new Color(0.20f, 0.30f, 0.46f), Color.white, 18, () =>
            {
                GameSessionConfig.ForceTouchControls = !GameSessionConfig.ForceTouchControls;
                ApplyTouchControlsVisibility();
                RefreshToggleLabels();
            }, 46f);
            _touchToggleLabel = touchBtn.GetComponentInChildren<Text>();
            RefreshToggleLabels();

            UiBuilderUtility.CreateButton(win, "OpenAdminBtn", "Open Live NPC & Celebrity Admin (F9)", new Color(0.52f, 0.36f, 0.82f), Color.white, 19, () =>
            {
                SetPauseOpen(false);
                _adminUi?.Open();
            }, 50f);

            UiBuilderUtility.CreateButton(win, "ResumeBtn", "Resume Exploring Hanoi", new Color(0.18f, 0.72f, 0.46f), Color.white, 21, () => SetPauseOpen(false), 54f);
            UiBuilderUtility.CreateButton(win, "MainMenuBtn", "Save & Return to Main Menu", new Color(0.84f, 0.30f, 0.28f), Color.white, 20, () =>
            {
                FakeWorldNetworkManager.Instance?.ShutdownSession();
                FakeWorldGameManager.Instance?.ReturnToMainMenu();
            }, 50f);

            _pauseModal.SetActive(false);
        }

        private static Text CreateSettingLabel(Transform parent, string text)
        {
            RectTransform box = UiBuilderUtility.CreatePanel(parent, "SettingLbl", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 26f));
            box.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;
            return UiBuilderUtility.CreateText(box, "Text", text, 18, new Color(0.84f, 0.92f, 1f), TextAnchor.MiddleLeft);
        }

        private void RefreshToggleLabels()
        {
            if (_shadowToggleLabel != null)
            {
                _shadowToggleLabel.text = $"Shadows: {(GameSessionConfig.HighQualityShadows ? "Soft High (PC)" : "Performance (Android)")}";
            }

            if (_touchToggleLabel != null)
            {
                _touchToggleLabel.text = $"On-Screen Touch Controls (Android): {(GameSessionConfig.ForceTouchControls ? "ON" : "OFF")}";
            }
        }

        private void ApplyTouchControlsVisibility()
        {
            if (_touchControlsRoot != null)
            {
                _touchControlsRoot.SetActive(GameSessionConfig.ForceTouchControls);
            }
        }

        private void SetWorldMapOpen(bool open)
        {
            if (_worldMapModal == null || _worldMapModal.activeSelf == open)
            {
                return;
            }

            _worldMapModal.SetActive(open);
            if (open) FakeWorldGameManager.Instance?.PushUiModal();
            else FakeWorldGameManager.Instance?.PopUiModal();
        }

        private void SetPauseOpen(bool open)
        {
            if (_pauseModal == null || _pauseModal.activeSelf == open)
            {
                return;
            }

            _pauseModal.SetActive(open);
            if (open) FakeWorldGameManager.Instance?.PushUiModal();
            else FakeWorldGameManager.Instance?.PopUiModal();
        }

        private void TriggerPlayerEmote(int slot)
        {
            if (_localPlayerController != null)
            {
                _localPlayerController.TriggerEmote(slot);
            }
            else
            {
                _input?.TriggerVirtualEmote(slot);
            }
        }

        private void RefreshProgressUi(PlayerProgressData data)
        {
            if (data == null)
            {
                return;
            }

            if (_playerNameText != null)
            {
                _playerNameText.text = data.displayName;
            }

            if (_levelCoinsText != null)
            {
                _levelCoinsText.text = $"Lv. {data.level}  |  {data.coins} Coins  |  Hanoi";
            }

            if (_xpFillRect != null && FakeWorldGameManager.Instance != null)
            {
                float ratio = Mathf.Clamp01((float)data.xp / FakeWorldGameManager.Instance.GetXpRequiredForNextLevel());
                _xpFillRect.anchorMax = new Vector2(Mathf.Max(0.04f, ratio), 1f);
            }
        }

        private void RefreshQuestTracker()
        {
            if (_questTrackerText == null || QuestManager.Instance == null)
            {
                return;
            }

            List<ActiveQuestView> active = QuestManager.Instance.GetActiveQuestViews();
            string header = $"<color=#FFD166><b>ACTIVE QUESTS ({QuestManager.Instance.CompletedQuestCount}/{QuestManager.Instance.TotalQuestCount} Done)</b></color>\n";

            if (active.Count == 0)
            {
                _questTrackerText.text = header + "\nTalk to NPCs marked with <color=#FFD166><b>[!]</b></color> around Hoan Kiem Plaza, Sidewalk Cafe, Lantern Street, or Sky Star's Music Pavilion!";
                return;
            }

            System.Text.StringBuilder sb = new System.Text.StringBuilder(header);
            for (int i = 0; i < active.Count; i++)
            {
                ActiveQuestView q = active[i];
                string progressTag = q.Record.readyToTurnIn
                    ? "<color=#4CE08A>[Ready to Turn In!]</color>"
                    : $"<color=#70D6FF>({q.Record.currentCount}/{q.Definition.requiredCount})</color>";
                sb.AppendLine($"\n<b>{q.Definition.title}</b> {progressTag}");
                sb.AppendLine($"  - {q.Definition.targetLabel}");
            }

            _questTrackerText.text = sb.ToString();
            RebuildMinimapNpcDots();
        }

        private void HandleInteractionTargetChanged(IInteractable target)
        {
            if (_interactPromptRoot == null)
            {
                return;
            }

            bool show = target != null && !string.IsNullOrEmpty(target.InteractionPrompt);
            _interactPromptRoot.SetActive(show);
            if (show && _interactPromptText != null)
            {
                _interactPromptText.text = target.InteractionPrompt;
            }
        }

        private void ShowToast(string message, Color color)
        {
            if (_toastRoot == null || _toastText == null)
            {
                return;
            }

            _toastRoot.SetActive(true);
            _toastText.text = message;
            if (_toastBg != null)
            {
                _toastBg.color = new Color(color.r, color.g, color.b, 0.94f);
            }

            _toastTimer = 3.8f;
        }

        private void UpdateToastTimer()
        {
            if (_toastTimer <= 0f)
            {
                return;
            }

            _toastTimer -= Time.unscaledDeltaTime;
            if (_toastTimer <= 0f && _toastRoot != null)
            {
                _toastRoot.SetActive(false);
            }
        }

        private void RebuildMinimapNpcDots()
        {
            if (_minimapArea == null || NpcManager.Instance == null)
            {
                return;
            }

            foreach (var kv in _npcMinimapDots)
            {
                if (kv.Value != null)
                {
                    Destroy(kv.Value.gameObject);
                }
            }
            _npcMinimapDots.Clear();

            var agents = NpcManager.Instance.SpawnedAgents;
            for (int i = 0; i < agents.Count; i++)
            {
                NpcAgentController agent = agents[i];
                if (agent == null || agent.Data == null || !agent.Data.isActive)
                {
                    continue;
                }

                Color dotCol = agent.Data.isCelebritySlot
                    ? new Color(1.0f, 0.36f, 0.82f, 1f)
                    : new Color(1.0f, 0.84f, 0.24f, 1f);

                RectTransform dot = UiBuilderUtility.CreatePanel(_minimapArea, $"NpcDot_{agent.Data.id}", dotCol,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(9f, 9f));
                _npcMinimapDots[agent.Data.id] = dot;
            }
        }

        private void UpdateClockAndMinimap()
        {
            if (_clockText != null && DayNightCycleController.Instance != null)
            {
                string phase = DayNightCycleController.Instance.IsNightTime ? "Night" : "Day";
                _clockText.text = $"{DayNightCycleController.Instance.GetFormattedClock()} ({phase})";
            }

            if (_minimapArea == null)
            {
                return;
            }

            float halfMapPx = _minimapArea.rect.width * 0.46f;
            if (_localPlayer != null && _playerDot != null)
            {
                Vector2 norm = new Vector2(
                    Mathf.Clamp(_localPlayer.position.x / WorldHalfExtentForMap, -1f, 1f),
                    Mathf.Clamp(_localPlayer.position.z / WorldHalfExtentForMap, -1f, 1f));
                _playerDot.anchoredPosition = norm * halfMapPx;
            }

            if (NpcManager.Instance != null)
            {
                var agents = NpcManager.Instance.SpawnedAgents;
                for (int i = 0; i < agents.Count; i++)
                {
                    NpcAgentController agent = agents[i];
                    if (agent != null && agent.Data != null && _npcMinimapDots.TryGetValue(agent.Data.id, out RectTransform dot) && dot != null)
                    {
                        Vector2 norm = new Vector2(
                            Mathf.Clamp(agent.transform.position.x / WorldHalfExtentForMap, -1f, 1f),
                            Mathf.Clamp(agent.transform.position.z / WorldHalfExtentForMap, -1f, 1f));
                        dot.anchoredPosition = norm * halfMapPx;
                    }
                }
            }
        }
    }
}
