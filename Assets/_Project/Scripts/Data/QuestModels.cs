using System;
using System.Collections.Generic;
using UnityEngine;

namespace FakeWorld.Data
{
    public enum QuestObjectiveType
    {
        TalkToNpc = 0,
        VisitLocation = 1,
        CollectItems = 2,
        EmoteNearNpc = 3
    }

    [Serializable]
    public class QuestData
    {
        public string id;
        public string title;
        public string description;
        public string giverNpcId;
        public string turnInNpcId;
        public string objectiveType = "TalkToNpc";
        public string targetId;
        public string targetLabel;
        public int requiredCount = 1;
        public int rewardCoins = 100;
        public int rewardXp = 50;
        public string offerDialogue;
        public string inProgressDialogue;
        public string completeDialogue;

        public QuestObjectiveType ParsedObjectiveType
        {
            get
            {
                if (Enum.TryParse(objectiveType, true, out QuestObjectiveType parsed))
                {
                    return parsed;
                }

                return QuestObjectiveType.TalkToNpc;
            }
        }
    }

    [Serializable]
    public class QuestCatalog
    {
        public string schemaVersion = "1.0.0";
        public List<QuestData> quests = new List<QuestData>();
    }

    /// <summary>
    /// ScriptableObject representation of a FAKEWORLD quest.
    /// </summary>
    [CreateAssetMenu(fileName = "QuestDefinition", menuName = "FAKEWORLD/Quests/Quest Definition")]
    public class QuestDefinitionSO : ScriptableObject
    {
        public QuestData data = new QuestData();
    }
}
