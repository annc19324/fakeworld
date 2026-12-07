using System;
using System.Collections.Generic;
using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.NPC;
using FakeWorld.Player;
using FakeWorld.Quests;
using UnityEngine;

namespace FakeWorld.Dialogue
{
    public sealed class DialogueOption
    {
        public string Label;
        public Action OnSelected;
        public Color AccentColor = new Color(0.20f, 0.56f, 0.92f);
    }

    public sealed class DialogueViewModel
    {
        public string SpeakerName;
        public string SpeakerSubtitle;
        public string ActivityStatus;
        public string VerificationBadge;
        public string BodyText;
        public List<DialogueOption> Options = new List<DialogueOption>();
    }

    /// <summary>
    /// Coordinates NPC conversations, quest offers/turn-ins, biographical verification notes,
    /// and dialogue camera framing.
    /// </summary>
    public sealed class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        public bool IsDialogueOpen => _activeNpc != null;

        public event Action<DialogueViewModel> OnDialogueUpdated;
        public event Action OnDialogueClosed;

        private NpcAgentController _activeNpc;
        private ThirdPersonCameraController _cameraController;
        private int _greetingIndex;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void BindCamera(ThirdPersonCameraController cameraController)
        {
            _cameraController = cameraController;
        }

        public void StartDialogue(NpcAgentController npc, Transform interactor)
        {
            if (npc == null || npc.Data == null)
            {
                return;
            }

            if (_activeNpc != null)
            {
                CloseDialogue();
            }

            _activeNpc = npc;
            _greetingIndex = 0;

            _activeNpc.SetTalkingState(true, interactor);
            FakeWorldGameManager.Instance?.PushUiModal();
            _cameraController?.SetDialogueFocus(_activeNpc.transform);

            // Talking to an NPC can immediately satisfy TalkToNpc quest steps
            QuestManager.Instance?.NotifyTalkedToNpc(_activeNpc.Data.id);

            PresentRootGreeting();
        }

        public void CloseDialogue()
        {
            if (_activeNpc == null)
            {
                return;
            }

            _activeNpc.SetTalkingState(false, null);
            _activeNpc = null;

            _cameraController?.SetDialogueFocus(null);
            FakeWorldGameManager.Instance?.PopUiModal();
            OnDialogueClosed?.Invoke();
        }

        private void PresentRootGreeting()
        {
            if (_activeNpc == null)
            {
                return;
            }

            NpcData data = _activeNpc.Data;
            string line = (data.greetingLines != null && data.greetingLines.Count > 0)
                ? data.greetingLines[_greetingIndex % data.greetingLines.Count]
                : $"Hello! Welcome to {data.locationLabel}.";

            DialogueViewModel vm = CreateBaseViewModel(data, line);

            if (QuestManager.Instance != null)
            {
                QuestData turnIn = QuestManager.Instance.GetTurnInQuestForNpc(data.id);
                if (turnIn != null)
                {
                    vm.Options.Add(new DialogueOption
                    {
                        Label = $"[Complete Quest] {turnIn.title} (+{turnIn.rewardCoins} Coins, +{turnIn.rewardXp} XP)",
                        AccentColor = new Color(0.18f, 0.72f, 0.45f),
                        OnSelected = () => HandleCompleteQuest(turnIn)
                    });
                }

                QuestData available = QuestManager.Instance.GetAvailableQuestFromNpc(data.id);
                if (available != null)
                {
                    vm.Options.Add(new DialogueOption
                    {
                        Label = $"[New Quest] {available.title}",
                        AccentColor = new Color(0.95f, 0.62f, 0.16f),
                        OnSelected = () => PresentQuestOffer(available)
                    });
                }

                QuestData inProgress = QuestManager.Instance.GetInProgressQuestFromNpc(data.id);
                if (inProgress != null && turnIn == null)
                {
                    vm.Options.Add(new DialogueOption
                    {
                        Label = $"[Quest Hint] {inProgress.title}",
                        AccentColor = new Color(0.28f, 0.62f, 0.88f),
                        OnSelected = () => PresentSimpleReply(inProgress.inProgressDialogue)
                    });
                }
            }

            if (data.greetingLines != null && data.greetingLines.Count > 1)
            {
                vm.Options.Add(new DialogueOption
                {
                    Label = "Chat More",
                    AccentColor = new Color(0.26f, 0.56f, 0.86f),
                    OnSelected = () =>
                    {
                        _greetingIndex++;
                        PresentRootGreeting();
                    }
                });
            }

            if (data.cityLoreLines != null && data.cityLoreLines.Count > 0)
            {
                vm.Options.Add(new DialogueOption
                {
                    Label = "Ask About This City",
                    AccentColor = new Color(0.45f, 0.48f, 0.85f),
                    OnSelected = () => PresentSimpleReply(data.cityLoreLines[0])
                });
            }

            if (data.isCelebritySlot)
            {
                vm.Options.Add(new DialogueOption
                {
                    Label = "Profile & Verification Info",
                    AccentColor = new Color(0.56f, 0.40f, 0.76f),
                    OnSelected = () => PresentCelebrityVerificationInfo(data)
                });
            }

            vm.Options.Add(new DialogueOption
            {
                Label = "Goodbye",
                AccentColor = new Color(0.42f, 0.45f, 0.52f),
                OnSelected = CloseDialogue
            });

            OnDialogueUpdated?.Invoke(vm);
        }

        private void PresentQuestOffer(QuestData quest)
        {
            if (_activeNpc == null || quest == null)
            {
                return;
            }

            string text = $"{quest.offerDialogue}\n\nObjective: {quest.targetLabel}\nRewards: {quest.rewardCoins} Coins | {quest.rewardXp} XP";
            DialogueViewModel vm = CreateBaseViewModel(_activeNpc.Data, text);

            vm.Options.Add(new DialogueOption
            {
                Label = "Accept Quest",
                AccentColor = new Color(0.18f, 0.72f, 0.45f),
                OnSelected = () =>
                {
                    QuestManager.Instance?.AcceptQuest(quest.id);
                    CloseDialogue();
                }
            });

            vm.Options.Add(new DialogueOption
            {
                Label = "Maybe Later",
                AccentColor = new Color(0.45f, 0.48f, 0.54f),
                OnSelected = PresentRootGreeting
            });

            OnDialogueUpdated?.Invoke(vm);
        }

        private void HandleCompleteQuest(QuestData quest)
        {
            if (_activeNpc == null || quest == null)
            {
                return;
            }

            QuestManager.Instance?.CompleteQuest(quest.id);
            DialogueViewModel vm = CreateBaseViewModel(_activeNpc.Data, quest.completeDialogue);
            vm.Options.Add(new DialogueOption
            {
                Label = "Awesome! Thanks!",
                AccentColor = new Color(0.18f, 0.72f, 0.45f),
                OnSelected = CloseDialogue
            });

            OnDialogueUpdated?.Invoke(vm);
        }

        private void PresentSimpleReply(string message)
        {
            if (_activeNpc == null)
            {
                return;
            }

            DialogueViewModel vm = CreateBaseViewModel(_activeNpc.Data, message);
            vm.Options.Add(new DialogueOption
            {
                Label = "Back",
                AccentColor = new Color(0.28f, 0.58f, 0.88f),
                OnSelected = PresentRootGreeting
            });
            vm.Options.Add(new DialogueOption
            {
                Label = "Goodbye",
                AccentColor = new Color(0.42f, 0.45f, 0.52f),
                OnSelected = CloseDialogue
            });

            OnDialogueUpdated?.Invoke(vm);
        }

        private void PresentCelebrityVerificationInfo(NpcData data)
        {
            string licenseLabel = data.usesAuthorizedLikeness
                ? "Authorized Likeness Asset"
                : "Original Stylized Archetype (Pending Official Likeness License)";

            string info =
                $"Archetype Slot: {data.archetypeReference}\n" +
                $"Licensing Status: {licenseLabel}\n" +
                $"Biographical Source: {data.biographicalSource}\n" +
                $"Last Verified: {data.lastVerifiedDate}\n" +
                $"Location Note: {data.locationDisclaimer}";

            PresentSimpleReply(info);
        }

        private DialogueViewModel CreateBaseViewModel(NpcData data, string body)
        {
            string badge = data.isCelebritySlot
                ? $"Celebrity Archetype Slot | Source Verified: {data.lastVerifiedDate} | {(data.usesAuthorizedLikeness ? "Licensed" : "Original Archetype")}"
                : $"Location: {data.locationLabel}";

            return new DialogueViewModel
            {
                SpeakerName = data.displayName,
                SpeakerSubtitle = $"{data.profession} - {data.titleBadge}",
                ActivityStatus = _activeNpc != null ? $"Activity: {_activeNpc.CurrentActivityLabel}" : string.Empty,
                VerificationBadge = badge,
                BodyText = body
            };
        }
    }
}
