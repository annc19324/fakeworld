using System;
using System.Collections.Generic;
using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.NPC;
using FakeWorld.World;
using UnityEngine;

namespace FakeWorld.Quests
{
    public enum NpcQuestPromptState
    {
        None = 0,
        AvailableToOffer = 1,
        InProgress = 2,
        ReadyToTurnIn = 3
    }

    public sealed class ActiveQuestView
    {
        public QuestData Definition;
        public ActiveQuestProgressRecord Record;
    }

    /// <summary>
    /// Data-driven quest engine tracking TalkToNpc, VisitLocation, CollectItems, and EmoteNearNpc objectives.
    /// Automatically persists state to FakeWorldGameManager and updates NPC & HUD indicators.
    /// </summary>
    public sealed class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        public event Action OnQuestStateChanged;

        private readonly Dictionary<string, QuestData> _questById = new Dictionary<string, QuestData>();
        private readonly List<QuestData> _allQuests = new List<QuestData>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            LoadQuests();
        }

        private void OnEnable()
        {
            CollectibleLantern.OnLanternActivated += HandleLanternActivated;
            LandmarkTrigger.OnLandmarkVisited += HandleLandmarkVisited;
        }

        private void OnDisable()
        {
            CollectibleLantern.OnLanternActivated -= HandleLanternActivated;
            LandmarkTrigger.OnLandmarkVisited -= HandleLandmarkVisited;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LoadQuests()
        {
            _questById.Clear();
            _allQuests.Clear();

            QuestCatalog catalog = ConfigRepository.GetQuests();
            if (catalog == null || catalog.quests == null)
            {
                return;
            }

            for (int i = 0; i < catalog.quests.Count; i++)
            {
                QuestData q = catalog.quests[i];
                if (q != null && !string.IsNullOrEmpty(q.id))
                {
                    _questById[q.id] = q;
                    _allQuests.Add(q);
                }
            }
        }

        public QuestData GetQuest(string questId)
        {
            _questById.TryGetValue(questId, out QuestData q);
            return q;
        }

        public List<ActiveQuestView> GetActiveQuestViews()
        {
            List<ActiveQuestView> result = new List<ActiveQuestView>();
            PlayerProgressData progress = FakeWorldGameManager.Instance != null ? FakeWorldGameManager.Instance.Progress : null;
            if (progress == null || progress.activeQuests == null)
            {
                return result;
            }

            for (int i = 0; i < progress.activeQuests.Count; i++)
            {
                ActiveQuestProgressRecord rec = progress.activeQuests[i];
                if (_questById.TryGetValue(rec.questId, out QuestData def))
                {
                    result.Add(new ActiveQuestView { Definition = def, Record = rec });
                }
            }

            return result;
        }

        public int CompletedQuestCount => FakeWorldGameManager.Instance?.Progress?.completedQuestIds?.Count ?? 0;
        public int TotalQuestCount => _allQuests.Count;

        public NpcQuestPromptState GetNpcQuestState(string npcId)
        {
            if (GetTurnInQuestForNpc(npcId) != null)
            {
                return NpcQuestPromptState.ReadyToTurnIn;
            }

            if (GetAvailableQuestFromNpc(npcId) != null)
            {
                return NpcQuestPromptState.AvailableToOffer;
            }

            if (GetInProgressQuestFromNpc(npcId) != null)
            {
                return NpcQuestPromptState.InProgress;
            }

            return NpcQuestPromptState.None;
        }

        public QuestData GetAvailableQuestFromNpc(string npcId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null)
            {
                return null;
            }

            for (int i = 0; i < _allQuests.Count; i++)
            {
                QuestData q = _allQuests[i];
                if (q.giverNpcId != npcId)
                {
                    continue;
                }

                if (IsCompleted(q.id) || FindActiveRecord(q.id) != null)
                {
                    continue;
                }

                return q;
            }

            return null;
        }

        public QuestData GetTurnInQuestForNpc(string npcId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null)
            {
                return null;
            }

            for (int i = 0; i < progress.activeQuests.Count; i++)
            {
                ActiveQuestProgressRecord rec = progress.activeQuests[i];
                if (!rec.readyToTurnIn)
                {
                    continue;
                }

                if (_questById.TryGetValue(rec.questId, out QuestData def) && def.turnInNpcId == npcId)
                {
                    return def;
                }
            }

            return null;
        }

        public QuestData GetInProgressQuestFromNpc(string npcId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null)
            {
                return null;
            }

            for (int i = 0; i < progress.activeQuests.Count; i++)
            {
                ActiveQuestProgressRecord rec = progress.activeQuests[i];
                if (rec.readyToTurnIn)
                {
                    continue;
                }

                if (_questById.TryGetValue(rec.questId, out QuestData def) && def.giverNpcId == npcId)
                {
                    return def;
                }
            }

            return null;
        }

        public bool AcceptQuest(string questId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null || !_questById.TryGetValue(questId, out QuestData def))
            {
                return false;
            }

            if (IsCompleted(questId) || FindActiveRecord(questId) != null)
            {
                return false;
            }

            progress.activeQuests.Add(new ActiveQuestProgressRecord
            {
                questId = questId,
                currentCount = 0,
                readyToTurnIn = false
            });

            FakeWorldGameManager.Instance.SaveNow();
            FakeWorldGameManager.Instance.ShowNotification($"Quest Accepted: {def.title}", new Color(0.32f, 0.74f, 1.0f));
            OnQuestStateChanged?.Invoke();
            return true;
        }

        public bool CompleteQuest(string questId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null || !_questById.TryGetValue(questId, out QuestData def))
            {
                return false;
            }

            ActiveQuestProgressRecord rec = FindActiveRecord(questId);
            if (rec == null || !rec.readyToTurnIn)
            {
                return false;
            }

            progress.activeQuests.Remove(rec);
            if (!progress.completedQuestIds.Contains(questId))
            {
                progress.completedQuestIds.Add(questId);
            }

            FakeWorldGameManager.Instance.GrantRewards(def.rewardCoins, def.rewardXp, $"Quest Complete: {def.title}");
            OnQuestStateChanged?.Invoke();
            return true;
        }

        public void NotifyTalkedToNpc(string npcId)
        {
            AdvanceObjectives(QuestObjectiveType.TalkToNpc, npcId, 1);
        }

        public void NotifyPlayerEmote(int emoteId, Vector3 playerPosition)
        {
            if (emoteId <= 0 || NpcManager.Instance == null)
            {
                return;
            }

            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null)
            {
                return;
            }

            for (int i = 0; i < progress.activeQuests.Count; i++)
            {
                ActiveQuestProgressRecord rec = progress.activeQuests[i];
                if (rec.readyToTurnIn || !_questById.TryGetValue(rec.questId, out QuestData def))
                {
                    continue;
                }

                if (def.ParsedObjectiveType != QuestObjectiveType.EmoteNearNpc)
                {
                    continue;
                }

                NpcAgentController targetNpc = NpcManager.Instance.GetAgent(def.targetId);
                if (targetNpc != null && Vector3.Distance(playerPosition, targetNpc.transform.position) <= 8.5f)
                {
                    AdvanceRecord(def, rec, 1);
                }
            }
        }

        private void HandleLanternActivated(string collectibleId, CollectibleLantern lantern)
        {
            AdvanceObjectives(QuestObjectiveType.CollectItems, collectibleId, 1);
        }

        private void HandleLandmarkVisited(string landmarkId, string landmarkName)
        {
            AdvanceObjectives(QuestObjectiveType.VisitLocation, landmarkId, 1);
        }

        private void AdvanceObjectives(QuestObjectiveType type, string targetId, int amount)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null || string.IsNullOrEmpty(targetId))
            {
                return;
            }

            for (int i = 0; i < progress.activeQuests.Count; i++)
            {
                ActiveQuestProgressRecord rec = progress.activeQuests[i];
                if (rec.readyToTurnIn || !_questById.TryGetValue(rec.questId, out QuestData def))
                {
                    continue;
                }

                if (def.ParsedObjectiveType == type && string.Equals(def.targetId, targetId, StringComparison.OrdinalIgnoreCase))
                {
                    AdvanceRecord(def, rec, amount);
                }
            }
        }

        private void AdvanceRecord(QuestData def, ActiveQuestProgressRecord rec, int amount)
        {
            rec.currentCount = Mathf.Min(def.requiredCount, rec.currentCount + amount);
            if (rec.currentCount >= def.requiredCount)
            {
                rec.readyToTurnIn = true;
                NpcData turnInNpc = NpcManager.Instance != null ? NpcManager.Instance.GetNpcData(def.turnInNpcId) : null;
                string npcName = turnInNpc != null ? turnInNpc.displayName : "the quest giver";
                FakeWorldGameManager.Instance?.ShowNotification($"Objective Complete! Return to {npcName}.", new Color(1.0f, 0.80f, 0.28f));
            }
            else
            {
                FakeWorldGameManager.Instance?.ShowNotification($"{def.title}: {rec.currentCount}/{def.requiredCount}", new Color(0.45f, 0.85f, 1.0f));
            }

            FakeWorldGameManager.Instance?.SaveNow();
            OnQuestStateChanged?.Invoke();
        }

        private bool IsCompleted(string questId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            return progress != null && progress.completedQuestIds.Contains(questId);
        }

        private ActiveQuestProgressRecord FindActiveRecord(string questId)
        {
            PlayerProgressData progress = FakeWorldGameManager.Instance?.Progress;
            if (progress == null)
            {
                return null;
            }

            for (int i = 0; i < progress.activeQuests.Count; i++)
            {
                if (progress.activeQuests[i].questId == questId)
                {
                    return progress.activeQuests[i];
                }
            }

            return null;
        }
    }
}
