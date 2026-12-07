using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.NPC;
using UnityEngine;
using UnityEngine.UI;

namespace FakeWorld.UI
{
    /// <summary>
    /// Live runtime Admin NPC Console (toggle with F9) enabling administrators to add, edit, move,
    /// activate, or deactivate local and celebrity-inspired NPCs without modifying source code.
    /// </summary>
    public sealed class RuntimeNpcAdminUi : MonoBehaviour
    {
        public bool IsOpen => _root != null && _root.activeSelf;

        private GameObject _root;
        private Transform _listContainer;
        private Text _selectedInfoText;
        private InputField _nameInput;
        private InputField _professionInput;
        private InputField _locationInput;
        private InputField _newNpcNameInput;
        private InputField _newNpcProfInput;

        private string _selectedNpcId;
        private Transform _localPlayerRef;

        public void Initialize(Transform parentCanvas)
        {
            BuildUi(parentCanvas);
            if (NpcManager.Instance != null)
            {
                NpcManager.Instance.OnNpcCatalogChanged += RefreshNpcList;
            }
        }

        private void OnDestroy()
        {
            if (NpcManager.Instance != null)
            {
                NpcManager.Instance.OnNpcCatalogChanged -= RefreshNpcList;
            }
        }

        public void BindLocalPlayer(Transform playerTransform)
        {
            _localPlayerRef = playerTransform;
        }

        public void Toggle()
        {
            if (IsOpen)
            {
                Close();
            }
            else
            {
                Open();
            }
        }

        public void Open()
        {
            if (_root == null || IsOpen)
            {
                return;
            }

            _root.SetActive(true);
            FakeWorldGameManager.Instance?.PushUiModal();
            RefreshNpcList();
        }

        public void Close()
        {
            if (_root == null || !IsOpen)
            {
                return;
            }

            _root.SetActive(false);
            FakeWorldGameManager.Instance?.PopUiModal();
        }

        private void BuildUi(Transform parentCanvas)
        {
            RectTransform overlay = UiBuilderUtility.CreateStretchedPanel(parentCanvas, "NpcAdminOverlay", new Color(0.03f, 0.05f, 0.10f, 0.80f));
            _root = overlay.gameObject;

            RectTransform window = UiBuilderUtility.CreatePanel(
                overlay,
                "AdminWindow",
                new Color(0.09f, 0.12f, 0.21f, 0.98f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(1260f, 760f));

            // Header
            RectTransform header = UiBuilderUtility.CreatePanel(
                window,
                "Header",
                new Color(0.16f, 0.24f, 0.40f, 1f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 64f));

            Text title = UiBuilderUtility.CreateText(header, "Title", "FAKEWORLD ADMIN - LIVE NPC & CELEBRITY SLOT MANAGER (F9)", 24, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleLeft, FontStyle.Bold);
            title.rectTransform.offsetMin = new Vector2(22f, 0f);

            Button closeBtn = UiBuilderUtility.CreateButton(header, "CloseBtn", "Close (F9)", new Color(0.84f, 0.28f, 0.28f), Color.white, 19, Close, 42f);
            RectTransform closeRt = closeBtn.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 0.5f);
            closeRt.anchorMax = new Vector2(1f, 0.5f);
            closeRt.pivot = new Vector2(1f, 0.5f);
            closeRt.anchoredPosition = new Vector2(-14f, 0f);
            closeRt.sizeDelta = new Vector2(140f, 42f);

            // Left column: NPC roster list
            RectTransform leftCol = UiBuilderUtility.CreatePanel(
                window,
                "RosterList",
                new Color(0.06f, 0.08f, 0.14f, 0.95f),
                new Vector2(0f, 0f),
                new Vector2(0.45f, 1f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            leftCol.offsetMin = new Vector2(18f, 18f);
            leftCol.offsetMax = new Vector2(-8f, -80f);
            UiBuilderUtility.AddVerticalLayout(leftCol.gameObject, 6f, 10);
            _listContainer = leftCol;

            // Right column: Editor + Add New NPC
            RectTransform rightCol = UiBuilderUtility.CreatePanel(
                window,
                "InspectorCol",
                new Color(0.07f, 0.10f, 0.17f, 0.95f),
                new Vector2(0.46f, 0f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            rightCol.offsetMin = new Vector2(8f, 18f);
            rightCol.offsetMax = new Vector2(-18f, -80f);
            UiBuilderUtility.AddVerticalLayout(rightCol.gameObject, 10f, 16);

            RectTransform infoPanel = UiBuilderUtility.CreatePanel(rightCol, "SelectedInfoPanel", new Color(0.12f, 0.16f, 0.26f, 0.9f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 145f));
            infoPanel.gameObject.AddComponent<LayoutElement>().preferredHeight = 145f;
            _selectedInfoText = UiBuilderUtility.CreateText(infoPanel, "SelectedInfo", "Select any NPC on the left to edit, move, or toggle active status.", 16, new Color(0.84f, 0.92f, 1f), TextAnchor.UpperLeft);
            _selectedInfoText.rectTransform.offsetMin = new Vector2(12f, 8f);
            _selectedInfoText.rectTransform.offsetMax = new Vector2(-12f, -8f);

            _nameInput = UiBuilderUtility.CreateInputField(rightCol, "EditName", "Display Name", string.Empty, 19, 42f);
            _professionInput = UiBuilderUtility.CreateInputField(rightCol, "EditProf", "Profession", string.Empty, 19, 42f);
            _locationInput = UiBuilderUtility.CreateInputField(rightCol, "EditLoc", "Location Label", string.Empty, 19, 42f);

            RectTransform actionRow = UiBuilderUtility.CreatePanel(rightCol, "ActionRow", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 48f));
            actionRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiBuilderUtility.AddHorizontalLayout(actionRow.gameObject, 8f, 0);
            UiBuilderUtility.CreateButton(actionRow, "SaveEditBtn", "Save Details", new Color(0.18f, 0.68f, 0.45f), Color.white, 17, ApplySelectedEdits, 44f);
            UiBuilderUtility.CreateButton(actionRow, "ToggleActiveBtn", "Toggle Active", new Color(0.92f, 0.58f, 0.16f), Color.white, 17, ToggleSelectedActive, 44f);
            UiBuilderUtility.CreateButton(actionRow, "MoveHereBtn", "Move To Player", new Color(0.24f, 0.58f, 0.94f), Color.white, 17, MoveSelectedToPlayer, 44f);

            // Divider + Add New NPC Section
            RectTransform addHeader = UiBuilderUtility.CreatePanel(rightCol, "AddHeader", new Color(0.14f, 0.22f, 0.36f, 0.9f), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 34f));
            addHeader.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;
            UiBuilderUtility.CreateText(addHeader, "AddHeaderTxt", "ADD NEW NPC LIVE (NO CODE REWRITE)", 17, new Color(1f, 0.86f, 0.36f), TextAnchor.MiddleCenter, FontStyle.Bold);

            _newNpcNameInput = UiBuilderUtility.CreateInputField(rightCol, "NewNpcName", "New NPC Name (e.g. Minh Anh)", string.Empty, 18, 40f);
            _newNpcProfInput = UiBuilderUtility.CreateInputField(rightCol, "NewNpcProf", "Profession (e.g. Street Musician)", string.Empty, 18, 40f);

            RectTransform addRow = UiBuilderUtility.CreatePanel(rightCol, "AddRow", new Color(0, 0, 0, 0), Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(0f, 48f));
            addRow.gameObject.AddComponent<LayoutElement>().preferredHeight = 48f;
            UiBuilderUtility.AddHorizontalLayout(addRow.gameObject, 8f, 0);
            UiBuilderUtility.CreateButton(addRow, "AddCitizenBtn", "+ Spawn Citizen Here", new Color(0.24f, 0.68f, 0.64f), Color.white, 17, () => SpawnNewNpc(false), 44f);
            UiBuilderUtility.CreateButton(addRow, "AddCelebBtn", "+ Spawn Celebrity Slot", new Color(0.62f, 0.38f, 0.86f), Color.white, 17, () => SpawnNewNpc(true), 44f);
            UiBuilderUtility.CreateButton(addRow, "ResetBtn", "Reset Defaults", new Color(0.68f, 0.26f, 0.26f), Color.white, 17, ResetDefaults, 44f);

            _root.SetActive(false);
        }

        private void RefreshNpcList()
        {
            if (_listContainer == null || NpcManager.Instance == null || NpcManager.Instance.Catalog == null)
            {
                return;
            }

            for (int i = _listContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_listContainer.GetChild(i).gameObject);
            }

            var npcs = NpcManager.Instance.Catalog.npcs;
            for (int i = 0; i < npcs.Count; i++)
            {
                NpcData npc = npcs[i];
                string status = npc.isActive ? "[ON]" : "[OFF]";
                string star = npc.isCelebritySlot ? "* " : string.Empty;
                string label = $"{status} {star}{npc.displayName} ({npc.cityId})";
                Color col = npc.id == _selectedNpcId
                    ? new Color(0.28f, 0.58f, 0.92f)
                    : npc.isActive
                        ? new Color(0.16f, 0.24f, 0.36f)
                        : new Color(0.14f, 0.14f, 0.18f);

                string capturedId = npc.id;
                UiBuilderUtility.CreateButton(_listContainer, $"Row_{npc.id}", label, col, Color.white, 16, () => SelectNpc(capturedId), 44f);
            }

            if (string.IsNullOrEmpty(_selectedNpcId) && npcs.Count > 0)
            {
                SelectNpc(npcs[0].id);
            }
            else if (!string.IsNullOrEmpty(_selectedNpcId))
            {
                UpdateSelectedInspector();
            }
        }

        private void SelectNpc(string npcId)
        {
            _selectedNpcId = npcId;
            UpdateSelectedInspector();
            RefreshNpcList();
        }

        private void UpdateSelectedInspector()
        {
            NpcData npc = NpcManager.Instance?.GetNpcData(_selectedNpcId);
            if (npc == null)
            {
                return;
            }

            _nameInput.text = npc.displayName;
            _professionInput.text = npc.profession;
            _locationInput.text = npc.locationLabel;

            _selectedInfoText.text =
                $"ID: {npc.id}  |  City: {npc.cityId}  |  Active: {npc.isActive}\n" +
                $"Archetype: {npc.archetypeReference}\n" +
                $"Licensing: {npc.licensingStatus} (Authorized Likeness: {npc.usesAuthorizedLikeness})\n" +
                $"Source: {npc.biographicalSource}\n" +
                $"Last Verified: {npc.lastVerifiedDate} | Disclaimer: {npc.locationDisclaimer}";
        }

        private void ApplySelectedEdits()
        {
            if (string.IsNullOrEmpty(_selectedNpcId))
            {
                return;
            }

            NpcManager.Instance?.UpdateNpcDetails(_selectedNpcId, _nameInput.text, _professionInput.text, _locationInput.text);
            FakeWorldGameManager.Instance?.ShowNotification("Updated NPC profile and persisted JSON override.", new Color(0.24f, 0.84f, 0.56f));
        }

        private void ToggleSelectedActive()
        {
            NpcData npc = NpcManager.Instance?.GetNpcData(_selectedNpcId);
            if (npc == null)
            {
                return;
            }

            if (!npc.isActive && npc.cityId != NpcManager.Instance.ActiveCityId)
            {
                Vector3 pos = GetPlacementPosition();
                NpcManager.Instance.MoveNpc(npc.id, pos, assignToActiveCity: true);
            }

            NpcManager.Instance.SetNpcActive(npc.id, !npc.isActive);
            FakeWorldGameManager.Instance?.ShowNotification($"{npc.displayName} is now {(npc.isActive ? "ACTIVE" : "INACTIVE")}.", new Color(1f, 0.82f, 0.30f));
        }

        private void MoveSelectedToPlayer()
        {
            if (string.IsNullOrEmpty(_selectedNpcId))
            {
                return;
            }

            Vector3 targetPos = GetPlacementPosition();
            NpcManager.Instance?.MoveNpc(_selectedNpcId, targetPos, assignToActiveCity: true);
            NpcManager.Instance?.SetNpcActive(_selectedNpcId, true);
            FakeWorldGameManager.Instance?.ShowNotification("Moved NPC to your position in Hanoi.", new Color(0.32f, 0.78f, 1f));
        }

        private void SpawnNewNpc(bool isCelebrity)
        {
            string npcName = string.IsNullOrWhiteSpace(_newNpcNameInput.text)
                ? (isCelebrity ? "Guest Star" : "Hanoi Friend")
                : _newNpcNameInput.text;
            string prof = string.IsNullOrWhiteSpace(_newNpcProfInput.text)
                ? (isCelebrity ? "Music Performer" : "Street Explorer")
                : _newNpcProfInput.text;

            Color randomColor = Color.HSVToRGB(Random.value, 0.62f, 0.92f);
            NpcData created = NpcManager.Instance?.AddCustomNpc(npcName, prof, GetPlacementPosition(), isCelebrity, randomColor);
            if (created != null)
            {
                _selectedNpcId = created.id;
                _newNpcNameInput.text = string.Empty;
                _newNpcProfInput.text = string.Empty;
                FakeWorldGameManager.Instance?.ShowNotification($"Spawned {created.displayName} in Hanoi!", new Color(0.26f, 0.84f, 0.58f));
            }
        }

        private void ResetDefaults()
        {
            _selectedNpcId = null;
            NpcManager.Instance?.ResetCatalogToDefaults();
            FakeWorldGameManager.Instance?.ShowNotification("Restored default NPC catalog.", new Color(1f, 0.72f, 0.28f));
        }

        private Vector3 GetPlacementPosition()
        {
            if (_localPlayerRef != null)
            {
                Vector3 pos = _localPlayerRef.position + _localPlayerRef.forward * 2.6f;
                pos.y = 0f;
                return pos;
            }

            return new Vector3(0f, 0f, -12f);
        }
    }
}
