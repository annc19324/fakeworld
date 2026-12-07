using System.Collections.Generic;
using FakeWorld.Dialogue;
using UnityEngine;
using UnityEngine.UI;

namespace FakeWorld.UI
{
    /// <summary>
    /// Stylized responsive NPC Dialogue panel with smooth typewriter text, speaker metadata,
    /// biographical verification notices for celebrity-inspired NPCs, and branching choice buttons.
    /// </summary>
    public sealed class DialogueUiController : MonoBehaviour
    {
        private GameObject _panelRoot;
        private Text _speakerNameText;
        private Text _speakerSubtitleText;
        private Text _badgeText;
        private Text _bodyText;
        private Transform _optionsContainer;

        private string _fullBodyText = string.Empty;
        private float _typewriterChars;
        private bool _isTyping;

        public void Initialize(Transform parentCanvas)
        {
            BuildUi(parentCanvas);
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueUpdated += HandleDialogueUpdated;
                DialogueManager.Instance.OnDialogueClosed += HandleDialogueClosed;
            }
        }

        private void OnDestroy()
        {
            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.OnDialogueUpdated -= HandleDialogueUpdated;
                DialogueManager.Instance.OnDialogueClosed -= HandleDialogueClosed;
            }
        }

        private void Update()
        {
            if (!_isTyping || _bodyText == null)
            {
                return;
            }

            _typewriterChars += Time.unscaledDeltaTime * 75f;
            int count = Mathf.Min(_fullBodyText.Length, Mathf.FloorToInt(_typewriterChars));
            _bodyText.text = _fullBodyText.Substring(0, count);
            if (count >= _fullBodyText.Length)
            {
                _isTyping = false;
            }
        }

        private void BuildUi(Transform parentCanvas)
        {
            RectTransform card = UiBuilderUtility.CreatePanel(
                parentCanvas,
                "DialoguePanel",
                new Color(0.08f, 0.11f, 0.19f, 0.94f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 34f),
                new Vector2(1180f, 375f));

            _panelRoot = card.gameObject;

            // Top vibrant accent bar
            UiBuilderUtility.CreatePanel(
                card,
                "AccentStrip",
                new Color(0.24f, 0.74f, 0.98f, 1f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 6f));

            // Header row
            RectTransform header = UiBuilderUtility.CreatePanel(
                card,
                "Header",
                new Color(0.12f, 0.17f, 0.28f, 0.9f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -6f),
                new Vector2(0f, 76f));

            _speakerNameText = UiBuilderUtility.CreateText(header, "SpeakerName", "NPC Name", 30, new Color(1.0f, 0.85f, 0.34f), TextAnchor.MiddleLeft, FontStyle.Bold);
            _speakerNameText.rectTransform.anchorMin = new Vector2(0f, 0.42f);
            _speakerNameText.rectTransform.anchorMax = new Vector2(0.62f, 1f);
            _speakerNameText.rectTransform.offsetMin = new Vector2(24f, 0f);

            _speakerSubtitleText = UiBuilderUtility.CreateText(header, "SpeakerSubtitle", "Profession", 19, new Color(0.76f, 0.86f, 0.98f), TextAnchor.MiddleLeft);
            _speakerSubtitleText.rectTransform.anchorMin = new Vector2(0f, 0f);
            _speakerSubtitleText.rectTransform.anchorMax = new Vector2(0.62f, 0.45f);
            _speakerSubtitleText.rectTransform.offsetMin = new Vector2(24f, 4f);

            _badgeText = UiBuilderUtility.CreateText(header, "VerificationBadge", string.Empty, 16, new Color(0.68f, 0.94f, 0.82f), TextAnchor.MiddleRight);
            _badgeText.rectTransform.anchorMin = new Vector2(0.55f, 0f);
            _badgeText.rectTransform.anchorMax = new Vector2(1f, 1f);
            _badgeText.rectTransform.offsetMax = new Vector2(-22f, 0f);

            // Body dialogue area (click to skip typewriter)
            RectTransform bodyHolder = UiBuilderUtility.CreatePanel(
                card,
                "BodyArea",
                new Color(0f, 0f, 0f, 0f),
                new Vector2(0f, 0.38f),
                new Vector2(1f, 0.78f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero);
            bodyHolder.offsetMin = new Vector2(26f, 8f);
            bodyHolder.offsetMax = new Vector2(-26f, -8f);

            Button skipBtn = bodyHolder.gameObject.AddComponent<Button>();
            skipBtn.transition = Selectable.Transition.None;
            skipBtn.onClick.AddListener(CompleteTypewriterImmediate);

            _bodyText = UiBuilderUtility.CreateText(bodyHolder, "BodyText", string.Empty, 24, Color.white, TextAnchor.UpperLeft);

            // Options row
            RectTransform optionsRect = UiBuilderUtility.CreatePanel(
                card,
                "OptionsRow",
                new Color(0.06f, 0.08f, 0.14f, 0.65f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0.36f),
                new Vector2(0.5f, 0f),
                Vector2.zero,
                Vector2.zero);
            optionsRect.offsetMin = new Vector2(16f, 12f);
            optionsRect.offsetMax = new Vector2(-16f, -8f);

            UiBuilderUtility.AddHorizontalLayout(optionsRect.gameObject, 12f, 10);
            _optionsContainer = optionsRect;

            _panelRoot.SetActive(false);
        }

        private void HandleDialogueUpdated(DialogueViewModel vm)
        {
            if (_panelRoot == null || vm == null)
            {
                return;
            }

            _panelRoot.SetActive(true);
            _speakerNameText.text = vm.SpeakerName;
            _speakerSubtitleText.text = string.IsNullOrEmpty(vm.ActivityStatus)
                ? vm.SpeakerSubtitle
                : $"{vm.SpeakerSubtitle}  |  {vm.ActivityStatus}";
            _badgeText.text = vm.VerificationBadge;

            _fullBodyText = vm.BodyText ?? string.Empty;
            _typewriterChars = 0f;
            _isTyping = true;
            _bodyText.text = string.Empty;

            // Rebuild option buttons
            for (int i = _optionsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(_optionsContainer.GetChild(i).gameObject);
            }

            List<DialogueOption> options = vm.Options;
            for (int i = 0; i < options.Count; i++)
            {
                DialogueOption opt = options[i];
                UiBuilderUtility.CreateButton(
                    _optionsContainer,
                    $"DialogueOpt_{i}",
                    opt.Label,
                    opt.AccentColor,
                    Color.white,
                    20,
                    () => opt.OnSelected?.Invoke(),
                    preferredHeight: 62f);
            }
        }

        private void HandleDialogueClosed()
        {
            if (_panelRoot != null)
            {
                _panelRoot.SetActive(false);
            }

            _isTyping = false;
        }

        private void CompleteTypewriterImmediate()
        {
            if (_isTyping && _bodyText != null)
            {
                _bodyText.text = _fullBodyText;
                _isTyping = false;
            }
        }
    }
}
