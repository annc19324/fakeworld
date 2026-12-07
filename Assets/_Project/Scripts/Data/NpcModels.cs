using System;
using System.Collections.Generic;
using UnityEngine;

namespace FakeWorld.Data
{
    [Serializable]
    public class NpcAppearanceData
    {
        public string skinColorHex = "#FFD6B8";
        public string hairColorHex = "#231F20";
        public string topColorHex = "#4EA8DE";
        public string bottomColorHex = "#2B3A55";
        public string accentColorHex = "#FFD166";
        public string headwear = "None"; // None, ConicalHat, Cap, Beanie
        public bool hasSunglasses;
        public string heldProp = "None"; // None, Microphone, CoffeeCup, Lantern, Camera, Clipboard
        public float heightScale = 1.0f;
    }

    [Serializable]
    public class NpcScheduleEntry
    {
        public float startHour;
        public float endHour;
        public string activityName;
        public Vector3Dto targetPosition;
    }

    /// <summary>
    /// Configurable NPC record supporting both local citizens and famous-personality-inspired celebrity slots.
    /// </summary>
    [Serializable]
    public class NpcData
    {
        public string id;
        public string displayName;
        public string titleBadge;
        public string archetypeReference;
        public string profession;
        public string personality;
        public string cityId = "hanoi";
        public string homeCityId = "hanoi";
        public string locationLabel;

        // Celebrity & biographical verification metadata (Section 4 compliance)
        public bool isCelebritySlot;
        public bool usesAuthorizedLikeness;
        public string licensingStatus = "OriginalAsset";
        public string biographicalSource;
        public string lastVerifiedDate = "2026-12-07";
        public string locationDisclaimer;

        // Runtime activation and world placement
        public bool isActive = true;
        public Vector3Dto spawnPosition;
        public float spawnYaw;

        public NpcAppearanceData appearance = new NpcAppearanceData();
        public List<NpcScheduleEntry> dailySchedule = new List<NpcScheduleEntry>();
        public List<string> greetingLines = new List<string>();
        public List<string> cityLoreLines = new List<string>();
        public List<string> questIds = new List<string>();
    }

    [Serializable]
    public class NpcCatalog
    {
        public string schemaVersion = "1.0.0";
        public string lastConfigUpdated = "2026-12-07";
        public List<NpcData> npcs = new List<NpcData>();
    }

    /// <summary>
    /// ScriptableObject asset allowing Unity designers and admins to configure NPCs directly in the Inspector.
    /// </summary>
    [CreateAssetMenu(fileName = "NpcProfile", menuName = "FAKEWORLD/NPC/NPC Profile")]
    public class NpcProfileSO : ScriptableObject
    {
        public NpcData data = new NpcData();
    }
}
