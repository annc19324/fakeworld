using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Dialogue;
using FakeWorld.Input;
using FakeWorld.Networking;
using FakeWorld.NPC;
using FakeWorld.Player;
using FakeWorld.Quests;
using FakeWorld.UI;
using UnityEngine;

namespace FakeWorld.World
{
    /// <summary>
    /// Self-healing Phase 1 & 2-Player Multiplayer scene orchestrator for HanoiOldQuarter.unity.
    /// Reuses Editor-baked city and NetworkManager objects when available, or constructs everything cleanly at runtime.
    /// </summary>
    public sealed class CitySceneBootstrap : MonoBehaviour
    {
        [SerializeField] private string cityId = GameConstants.DefaultCityId;

        private PlayerInputReader _inputReader;
        private ThirdPersonCameraController _cameraController;
        private DayNightCycleController _dayNight;
        private HanoiCityBuilder _cityBuilder;
        private GameHudController _hud;

        private async void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            EnsureCoreManagers();
            EnsureLightingAndCamera();
            EnsureCityWorld();
            EnsureNpcSystem();
            BuildAllUi();

            NetworkPlayerAvatar.OnLocalPlayerReady += HandleNetworkLocalPlayerReady;

            if (GameSessionConfig.IsMultiplayerMode && FakeWorldNetworkManager.Instance != null)
            {
                FakeWorldNetworkManager.Instance.SetSpawnPoints(_cityBuilder.MultiplayerSpawnPoints);
                bool mpStarted = await FakeWorldNetworkManager.Instance.StartConfiguredSessionAsync();
                if (!mpStarted)
                {
                    // Graceful fallback so the scene remains 100% playable even if NetworkPlayer prefab wasn't baked yet
                    SpawnSoloPlayer();
                }
            }
            else
            {
                SpawnSoloPlayer();
            }
        }

        private void OnDestroy()
        {
            NetworkPlayerAvatar.OnLocalPlayerReady -= HandleNetworkLocalPlayerReady;
        }

        private void EnsureCoreManagers()
        {
            GameObject systemsRoot = GameObject.Find("FAKEWORLD_Systems");
            if (systemsRoot == null)
            {
                systemsRoot = new GameObject("FAKEWORLD_Systems");
            }

            if (FakeWorldGameManager.Instance == null)
            {
                systemsRoot.AddComponent<FakeWorldGameManager>();
            }

            if (QuestManager.Instance == null)
            {
                systemsRoot.AddComponent<QuestManager>();
            }

            if (DialogueManager.Instance == null)
            {
                systemsRoot.AddComponent<DialogueManager>();
            }

            if (NpcManager.Instance == null)
            {
                systemsRoot.AddComponent<NpcManager>();
            }

            _inputReader = FindFirstObjectByType<PlayerInputReader>();
            if (_inputReader == null)
            {
                _inputReader = systemsRoot.AddComponent<PlayerInputReader>();
            }

            if (FakeWorldNetworkManager.Instance == null)
            {
                systemsRoot.AddComponent<FakeWorldNetworkManager>();
            }
        }

        private void EnsureLightingAndCamera()
        {
            Light sunLight = null;
            Light[] lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i].type == LightType.Directional)
                {
                    sunLight = lights[i];
                    break;
                }
            }

            if (sunLight == null)
            {
                GameObject sunGo = new GameObject("Directional Sun");
                sunLight = sunGo.AddComponent<Light>();
                sunLight.type = LightType.Directional;
            }

            _dayNight = FindFirstObjectByType<DayNightCycleController>();
            if (_dayNight == null)
            {
                GameObject dnGo = new GameObject("DayNightCycle");
                _dayNight = dnGo.AddComponent<DayNightCycleController>();
            }
            _dayNight.Initialize(sunLight);

            Camera mainCam = Camera.main;
            if (mainCam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                mainCam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            mainCam.nearClipPlane = 0.2f;
            mainCam.farClipPlane = 240f;
            mainCam.fieldOfView = 55f;

            _cameraController = mainCam.GetComponent<ThirdPersonCameraController>();
            if (_cameraController == null)
            {
                _cameraController = mainCam.gameObject.AddComponent<ThirdPersonCameraController>();
            }

            DialogueManager.Instance?.BindCamera(_cameraController);
        }

        private void EnsureCityWorld()
        {
            _cityBuilder = FindFirstObjectByType<HanoiCityBuilder>();
            if (_cityBuilder == null)
            {
                GameObject cityGo = new GameObject("HanoiCityRoot");
                _cityBuilder = cityGo.AddComponent<HanoiCityBuilder>();
            }

            // Only build dynamically if the Editor Generator did not already bake HanoiOldQuarter_World into the scene
            Transform bakedWorld = _cityBuilder.transform.Find("HanoiOldQuarter_World");
            if (bakedWorld == null)
            {
                _cityBuilder.BuildCity(_dayNight);
            }
            else
            {
                _dayNight?.ScanAndRegisterSceneNightLights(bakedWorld);
            }
        }

        private void EnsureNpcSystem()
        {
            NpcManager.Instance?.Initialize(cityId);
        }

        private void BuildAllUi()
        {
            Canvas hudCanvas = UiBuilderUtility.CreateResponsiveCanvas("FAKEWORLD_HUD_Canvas", 10);

            MultiplayerChatUiController chatUi = hudCanvas.gameObject.AddComponent<MultiplayerChatUiController>();
            chatUi.Initialize(hudCanvas.transform);

            DialogueUiController dialogueUi = hudCanvas.gameObject.AddComponent<DialogueUiController>();
            dialogueUi.Initialize(hudCanvas.transform);

            RuntimeNpcAdminUi adminUi = hudCanvas.gameObject.AddComponent<RuntimeNpcAdminUi>();
            adminUi.Initialize(hudCanvas.transform);

            _hud = hudCanvas.gameObject.AddComponent<GameHudController>();
            _hud.Initialize(hudCanvas.transform, _inputReader, chatUi, adminUi);
        }

        private void SpawnSoloPlayer()
        {
            GameObject playerGo = new GameObject("Player_Solo");
            playerGo.tag = "Player";
            playerGo.transform.position = _cityBuilder.SoloSpawnPosition;

            playerGo.AddComponent<CharacterController>();
            ThirdPersonPlayerController controller = playerGo.AddComponent<ThirdPersonPlayerController>();
            ProceduralCharacterAnimator animator = playerGo.AddComponent<ProceduralCharacterAnimator>();
            PlayerInteractionScanner scanner = playerGo.AddComponent<PlayerInteractionScanner>();

            NpcAppearanceData appearance = new NpcAppearanceData
            {
                topColorHex = "#" + ColorUtility.ToHtmlStringRGB(GameSessionConfig.PlayerOutfitColor),
                bottomColorHex = "#29354D",
                accentColorHex = "#FFD166",
                headwear = "None",
                heldProp = "None"
            };

            CharacterVisualRig rig = StylizedCharacterMeshBuilder.BuildAvatar(
                playerGo.transform,
                appearance,
                $"{GameSessionConfig.PlayerDisplayName} (You)",
                new Color(0.55f, 0.96f, 1.0f),
                addBackpack: true);

            animator.BindRig(rig);
            controller.Initialize(_inputReader, _cameraController.transform);
            controller.TeleportTo(_cityBuilder.SoloSpawnPosition, 0f);
            controller.OnEmotePerformed += (emoteId, pos) => QuestManager.Instance?.NotifyPlayerEmote(emoteId, pos);
            scanner.Initialize(_inputReader);

            _cameraController.Initialize(playerGo.transform, _inputReader, 12f);
            _hud.BindLocalPlayer(playerGo.transform, controller, scanner);
        }

        private void HandleNetworkLocalPlayerReady(NetworkPlayerAvatar localAvatar)
        {
            if (localAvatar == null || _hud == null)
            {
                return;
            }

            _hud.BindLocalPlayer(
                localAvatar.transform,
                localAvatar.GetComponent<ThirdPersonPlayerController>(),
                localAvatar.GetComponent<PlayerInteractionScanner>());
        }
    }
}
