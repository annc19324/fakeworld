using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Player;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace FakeWorld.UI
{
    /// <summary>
    /// Full responsive Main Menu for FAKEWORLD - YOUR SECOND WORLD.
    /// Includes a live animated 3D avatar showcase, Quick Customization, Solo Play,
    /// Two-Player Multiplayer Lobby (LAN/Localhost + Unity Relay), 6-City World Map Preview, and Settings.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        private static readonly Color[] OutfitPalette =
        {
            new Color(0.22f, 0.71f, 1.0f), // Sky Blue
            new Color(1.0f, 0.42f, 0.56f), // Coral Pink
            new Color(0.24f, 0.80f, 0.56f), // Mint Emerald
            new Color(1.0f, 0.74f, 0.24f), // Hanoi Gold
            new Color(0.66f, 0.45f, 0.96f), // Neon Violet
            new Color(0.92f, 0.34f, 0.26f)  // Scarlet Red
        };

        private Transform _previewAvatarRoot;
        private CharacterVisualRig _previewRig;
        private ProceduralCharacterAnimator _previewAnimator;

        private InputField _nameInput;
        private InputField _lanIpInput;
        private InputField _lanPortInput;
        private InputField _relayCodeInput;
        private Text _statusBanner;
        private GameObject _worldMapPreviewModal;
        private Text _worldMapInfoText;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;

            Build3DShowcaseStage();
            BuildMenuUi();
        }

        private void Update()
        {
            if (_previewAvatarRoot != null)
            {
                _previewAvatarRoot.Rotate(Vector3.up, 20f * Time.deltaTime, Space.Self);
            }
        }

        private void Build3DShowcaseStage()
        {
            // Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }

            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.74f, 0.96f);
            cam.transform.SetPositionAndRotation(new Vector3(-1.8f, 2.35f, -5.6f), Quaternion.Euler(11f, 18f, 0f));

            // Warm stylized sunlight
            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                GameObject lightGo = new GameObject("MenuSunLight");
                sun = lightGo.AddComponent<Light>();
                sun.type = LightType.Directional;
            }
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            sun.intensity = 1.35f;
            sun.color = new Color(1.0f, 0.96f, 0.88f);

            // Stylized emerald water & showcase island pedestal on the right side of the menu
            GameObject stage = new GameObject("MenuShowcaseDiorama");
            stage.transform.position = new Vector3(1.55f, 0f, 0f);

            Material waterMat = StylizedMaterialFactory.GetWaterMaterial(new Color(0.11f, 0.65f, 0.60f));
            Material islandMat = StylizedMaterialFactory.GetColor(new Color(0.42f, 0.76f, 0.42f), 0.16f);
            Material stoneMat = StylizedMaterialFactory.GetColor(new Color(0.92f, 0.87f, 0.76f), 0.22f);
            Material scarletMat = StylizedMaterialFactory.GetColor(new Color(0.88f, 0.22f, 0.20f), 0.30f);
            Material goldMat = StylizedMaterialFactory.GetEmissive(new Color(1f, 0.76f, 0.22f), new Color(1f, 0.72f, 0.20f), 1.6f);

            CreateShowcasePrim(PrimitiveType.Cylinder, stage.transform, new Vector3(0f, -0.35f, 0f), new Vector3(26f, 0.12f, 26f), waterMat);
            CreateShowcasePrim(PrimitiveType.Cylinder, stage.transform, new Vector3(0f, -0.05f, 0f), new Vector3(3.8f, 0.30f, 3.8f), islandMat);
            CreateShowcasePrim(PrimitiveType.Cylinder, stage.transform, new Vector3(0f, 0.14f, 0f), new Vector3(2.4f, 0.16f, 2.4f), stoneMat);

            // Mini decorative archway & glowing lantern behind avatar
            CreateShowcasePrim(PrimitiveType.Cylinder, stage.transform, new Vector3(-1.35f, 1.3f, 1.15f), new Vector3(0.18f, 1.25f, 0.18f), scarletMat);
            CreateShowcasePrim(PrimitiveType.Cylinder, stage.transform, new Vector3(1.35f, 1.3f, 1.15f), new Vector3(0.18f, 1.25f, 0.18f), scarletMat);
            CreateShowcasePrim(PrimitiveType.Cube, stage.transform, new Vector3(0f, 2.55f, 1.15f), new Vector3(3.2f, 0.28f, 0.32f), scarletMat);
            CreateShowcasePrim(PrimitiveType.Sphere, stage.transform, new Vector3(0f, 2.15f, 1.15f), new Vector3(0.32f, 0.40f, 0.32f), goldMat);

            // Live 3D customizable player avatar
            GameObject avatarGo = new GameObject("AvatarPreview");
            avatarGo.transform.SetParent(stage.transform, false);
            avatarGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            avatarGo.transform.localEulerAngles = new Vector3(0f, 175f, 0f);
            _previewAvatarRoot = avatarGo.transform;

            NpcAppearanceData appearance = new NpcAppearanceData
            {
                topColorHex = "#" + ColorUtility.ToHtmlStringRGB(GameSessionConfig.PlayerOutfitColor),
                bottomColorHex = "#29354D",
                accentColorHex = "#FFD166",
                headwear = "None",
                heldProp = "None"
            };

            _previewRig = StylizedCharacterMeshBuilder.BuildAvatar(
                _previewAvatarRoot,
                appearance,
                GameSessionConfig.PlayerDisplayName,
                new Color(1f, 0.96f, 0.72f),
                addBackpack: true);

            _previewAnimator = avatarGo.AddComponent<ProceduralCharacterAnimator>();
            _previewAnimator.BindRig(_previewRig);
            _previewAnimator.PlayEmote(1, 3.0f);
        }

        private void BuildMenuUi()
        {
            Canvas canvas = UiBuilderUtility.CreateResponsiveCanvas("MainMenuCanvas", 0);

            // Left control card
            RectTransform leftPanel = UiBuilderUtility.CreatePanel(
                canvas.transform,
                "MenuCard",
                new Color(0.07f, 0.10f, 0.19f, 0.92f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(0f, 0.5f),
                new Vector2(44f, 0f),
                new Vector2(690f, 960f));

            UiBuilderUtility.AddVerticalLayout(leftPanel.gameObject, 12f, 26);

            // Title & Slogan
            RectTransform brandBox = UiBuilderUtility.CreatePanel(leftPanel, "BrandBox", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 108f));
            brandBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 108f;
            Text title = UiBuilderUtility.CreateText(brandBox, "Logo", GameConstants.GameName, 54, new Color(1.0f, 0.84f, 0.28f), TextAnchor.UpperLeft, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0f, 0.36f);
            Text slogan = UiBuilderUtility.CreateText(brandBox, "Slogan", $"{GameConstants.GameSlogan}  |  {GameConstants.PrototypeVersion}", 18, new Color(0.68f, 0.90f, 1.0f), TextAnchor.LowerLeft, FontStyle.Bold);
            slogan.rectTransform.anchorMax = new Vector2(1f, 0.42f);

            // Avatar Customization quick bar
            CreateSectionHeader(leftPanel, "YOUR AVATAR IDENTITY");
            _nameInput = UiBuilderUtility.CreateInputField(leftPanel, "PlayerNameInput", "Enter Display Name", GameSessionConfig.PlayerDisplayName, 20, 46f);
            _nameInput.onValueChanged.AddListener(val =>
            {
                GameSessionConfig.PlayerDisplayName = val;
                _previewRig?.SetOverheadText(GameSessionConfig.PlayerDisplayName, new Color(1f, 0.96f, 0.72f));
            });

            RectTransform swatchRow = UiBuilderUtility.CreatePanel(leftPanel, "OutfitSwatches", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 44f));
            swatchRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            UiBuilderUtility.AddHorizontalLayout(swatchRow.gameObject, 8f, 0);
            for (int i = 0; i < OutfitPalette.Length; i++)
            {
                Color col = OutfitPalette[i];
                UiBuilderUtility.CreateButton(swatchRow, $"Color_{i}", "Outfit", col, Color.white, 15, () =>
                {
                    GameSessionConfig.PlayerOutfitColor = col;
                    _previewRig?.SetOutfitColor(col);
                    _previewAnimator?.PlayEmote(2, 1.5f);
                }, 40f);
            }

            // Phase 1 Play Solo CTA
            CreateSectionHeader(leftPanel, "PHASE 1 - HANOI OLD QUARTER");
            UiBuilderUtility.CreateButton(leftPanel, "PlaySoloBtn", "PLAY SOLO  (Hanoi - Old Quarter & Hoan Kiem)", new Color(0.16f, 0.74f, 0.46f), Color.white, 22, LaunchSolo, 62f);

            // Two-Player Multiplayer Prototype section
            CreateSectionHeader(leftPanel, "TWO-PLAYER MULTIPLAYER PROTOTYPE (NETCODE FOR GAMEOBJECTS)");

            RectTransform lanInputs = UiBuilderUtility.CreatePanel(leftPanel, "LanInputs", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 44f));
            lanInputs.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            UiBuilderUtility.AddHorizontalLayout(lanInputs.gameObject, 8f, 0);
            _lanIpInput = UiBuilderUtility.CreateInputField(lanInputs, "LanIpInput", "Host IP (127.0.0.1)", GameSessionConfig.ServerAddress, 18, 42f);
            _lanPortInput = UiBuilderUtility.CreateInputField(lanInputs, "LanPortInput", "Port (7777)", GameSessionConfig.ServerPort.ToString(), 18, 42f);

            RectTransform lanBtns = UiBuilderUtility.CreatePanel(leftPanel, "LanBtns", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 48f));
            lanBtns.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiBuilderUtility.AddHorizontalLayout(lanBtns.gameObject, 8f, 0);
            UiBuilderUtility.CreateButton(lanBtns, "HostLanBtn", "Host 2P (LAN / Local)", new Color(0.22f, 0.58f, 0.94f), Color.white, 18, LaunchHostLan, 46f);
            UiBuilderUtility.CreateButton(lanBtns, "JoinLanBtn", "Join 2P (LAN / Local)", new Color(0.26f, 0.48f, 0.86f), Color.white, 18, LaunchClientLan, 46f);

            _relayCodeInput = UiBuilderUtility.CreateInputField(leftPanel, "RelayCodeInput", "Unity Relay Join Code (e.g. ABC123)", string.Empty, 18, 42f);

            RectTransform relayBtns = UiBuilderUtility.CreatePanel(leftPanel, "RelayBtns", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 48f));
            relayBtns.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiBuilderUtility.AddHorizontalLayout(relayBtns.gameObject, 8f, 0);
            UiBuilderUtility.CreateButton(relayBtns, "HostRelayBtn", "Host Online (Unity Relay)", new Color(0.54f, 0.36f, 0.86f), Color.white, 18, LaunchHostRelay, 46f);
            UiBuilderUtility.CreateButton(relayBtns, "JoinRelayBtn", "Join Online (Relay Code)", new Color(0.42f, 0.34f, 0.76f), Color.white, 18, LaunchClientRelay, 46f);

            // Secondary buttons
            RectTransform footerBtns = UiBuilderUtility.CreatePanel(leftPanel, "FooterBtns", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 48f));
            footerBtns.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiBuilderUtility.AddHorizontalLayout(footerBtns.gameObject, 8f, 0);
            UiBuilderUtility.CreateButton(footerBtns, "WorldMapBtn", "6-City World Map Preview", new Color(0.92f, 0.58f, 0.18f), Color.white, 18, () => _worldMapPreviewModal.SetActive(true), 46f);
            UiBuilderUtility.CreateButton(footerBtns, "QuitBtn", "Quit Game", new Color(0.76f, 0.28f, 0.28f), Color.white, 18, QuitGame, 46f);

            RectTransform statusBox = UiBuilderUtility.CreatePanel(leftPanel, "StatusBox", new Color(0.11f, 0.16f, 0.26f, 0.9f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 52f));
            statusBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
            _statusBanner = UiBuilderUtility.CreateText(statusBox, "StatusText", "Ready! Tip: Run FAKEWORLD -> Setup Project in Unity Editor before testing 2-Player Multiplayer.", 15, new Color(0.78f, 0.90f, 1.0f), TextAnchor.MiddleCenter);
            _statusBanner.rectTransform.offsetMin = new Vector2(10f, 4f);
            _statusBanner.rectTransform.offsetMax = new Vector2(-10f, -4f);

            BuildWorldMapPreviewModal(canvas.transform);
        }

        private void BuildWorldMapPreviewModal(Transform parentCanvas)
        {
            RectTransform overlay = UiBuilderUtility.CreateStretchedPanel(parentCanvas, "MenuWorldMapOverlay", new Color(0.02f, 0.04f, 0.09f, 0.85f));
            _worldMapPreviewModal = overlay.gameObject;

            RectTransform win = UiBuilderUtility.CreatePanel(overlay, "Window", new Color(0.08f, 0.12f, 0.21f, 0.98f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(960f, 640f));

            UiBuilderUtility.AddVerticalLayout(win.gameObject, 12f, 22);

            RectTransform hdr = UiBuilderUtility.CreatePanel(win, "Header", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 44f));
            hdr.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
            UiBuilderUtility.CreateText(hdr, "Title", "FAKEWORLD - CONNECTED VIETNAMESE WORLD MAP", 24, new Color(1f, 0.85f, 0.32f), TextAnchor.MiddleCenter, FontStyle.Bold);

            RectTransform listPanel = UiBuilderUtility.CreatePanel(win, "CityInfoBox", new Color(0.11f, 0.16f, 0.26f, 0.95f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 455f));
            listPanel.gameObject.AddComponent<LayoutElement>().preferredHeight = 455f;
            _worldMapInfoText = UiBuilderUtility.CreateText(listPanel, "Info", string.Empty, 18, Color.white, TextAnchor.UpperLeft);
            _worldMapInfoText.supportRichText = true;
            _worldMapInfoText.rectTransform.offsetMin = new Vector2(18f, 14f);
            _worldMapInfoText.rectTransform.offsetMax = new Vector2(-18f, -14f);

            CityCatalog catalog = ConfigRepository.GetCities();
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            if (catalog != null && catalog.cities != null)
            {
                for (int i = 0; i < catalog.cities.Count; i++)
                {
                    CityData c = catalog.cities[i];
                    string badge = c.isPlayable ? "<color=#4CE08A>[PLAYABLE NOW]</color>" : $"<color=#FFD166>[Phase {c.releasePhase}]</color>";
                    sb.AppendLine($"<b>{i + 1}. {c.displayName}</b> {badge}");
                    sb.AppendLine($"   <color=#A8C8EA>{c.description}</color>\n");
                }
            }
            _worldMapInfoText.text = sb.ToString();

            UiBuilderUtility.CreateButton(win, "ClosePreview", "Close World Map", new Color(0.24f, 0.58f, 0.92f), Color.white, 20, () => _worldMapPreviewModal.SetActive(false), 50f);
            _worldMapPreviewModal.SetActive(false);
        }

        private static void CreateSectionHeader(Transform parent, string label)
        {
            RectTransform box = UiBuilderUtility.CreatePanel(parent, "SectionHeader", new Color(0.12f, 0.18f, 0.30f, 0.85f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0, 30f));
            box.gameObject.AddComponent<LayoutElement>().preferredHeight = 30f;
            Text txt = UiBuilderUtility.CreateText(box, "Text", label, 15, new Color(1f, 0.86f, 0.38f), TextAnchor.MiddleLeft, FontStyle.Bold);
            txt.rectTransform.offsetMin = new Vector2(10f, 0f);
        }

        private void ApplySessionInputs()
        {
            GameSessionConfig.PlayerDisplayName = _nameInput != null ? _nameInput.text : GameSessionConfig.PlayerDisplayName;
            GameSessionConfig.ServerAddress = _lanIpInput != null && !string.IsNullOrWhiteSpace(_lanIpInput.text)
                ? _lanIpInput.text.Trim()
                : GameConstants.DefaultServerAddress;

            if (_lanPortInput != null && ushort.TryParse(_lanPortInput.text, out ushort parsedPort) && parsedPort > 0)
            {
                GameSessionConfig.ServerPort = parsedPort;
            }
            else
            {
                GameSessionConfig.ServerPort = GameConstants.DefaultServerPort;
            }

            GameSessionConfig.RelayJoinCode = _relayCodeInput != null ? _relayCodeInput.text.Trim().ToUpperInvariant() : string.Empty;
        }

        private void LaunchSolo()
        {
            ApplySessionInputs();
            GameSessionConfig.LaunchMode = SessionLaunchMode.Solo;
            LoadHanoiScene();
        }

        private void LaunchHostLan()
        {
            ApplySessionInputs();
            GameSessionConfig.LaunchMode = SessionLaunchMode.HostLan;
            LoadHanoiScene();
        }

        private void LaunchClientLan()
        {
            ApplySessionInputs();
            GameSessionConfig.LaunchMode = SessionLaunchMode.ClientLan;
            LoadHanoiScene();
        }

        private void LaunchHostRelay()
        {
            ApplySessionInputs();
            GameSessionConfig.LaunchMode = SessionLaunchMode.HostRelay;
            LoadHanoiScene();
        }

        private void LaunchClientRelay()
        {
            ApplySessionInputs();
            if (string.IsNullOrWhiteSpace(GameSessionConfig.RelayJoinCode))
            {
                if (_statusBanner != null)
                {
                    _statusBanner.text = "Please enter the Host's Relay Join Code first.";
                }
                return;
            }

            GameSessionConfig.LaunchMode = SessionLaunchMode.ClientRelay;
            LoadHanoiScene();
        }

        private void LoadHanoiScene()
        {
            if (_statusBanner != null)
            {
                _statusBanner.text = $"Loading {GameConstants.HanoiSceneName}...";
            }

            SceneManager.LoadScene(GameConstants.HanoiSceneName);
        }

        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void CreateShowcasePrim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }
}
