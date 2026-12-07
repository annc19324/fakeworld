using System;
using System.Collections.Generic;
using System.IO;
using FakeWorld.Core;
using UnityEngine;

namespace FakeWorld.Data
{
    [Serializable]
    public class ActiveQuestProgressRecord
    {
        public string questId;
        public int currentCount;
        public bool readyToTurnIn;
    }

    [Serializable]
    public class PlayerProgressData
    {
        public string playerId;
        public string displayName = "Explorer";
        public string outfitColorHex = "#38B6FF";
        public int level = 1;
        public int xp;
        public int coins = 250;
        public string currentCityId = GameConstants.DefaultCityId;
        public List<string> discoveredLandmarks = new List<string>();
        public List<string> completedQuestIds = new List<string>();
        public List<ActiveQuestProgressRecord> activeQuests = new List<ActiveQuestProgressRecord>();
        public string lastSavedUtc;

        public static PlayerProgressData CreateDefault()
        {
            return new PlayerProgressData
            {
                playerId = Guid.NewGuid().ToString("N"),
                displayName = GameSessionConfig.PlayerDisplayName,
                outfitColorHex = "#" + ColorUtility.ToHtmlStringRGB(GameSessionConfig.PlayerOutfitColor),
                level = 1,
                xp = 0,
                coins = 250,
                currentCityId = GameConstants.DefaultCityId,
                lastSavedUtc = DateTime.UtcNow.ToString("O")
            };
        }
    }

    /// <summary>
    /// Abstraction enabling Phase 1 local JSON saves and seamless Phase 4/5 migration
    /// to an authoritative ASP.NET Core Web API + PostgreSQL backend.
    /// </summary>
    public interface IPlayerPersistenceService
    {
        PlayerProgressData LoadProgress();
        void SaveProgress(PlayerProgressData data);
        void ResetProgress();
    }

    /// <summary>
    /// Local persistent JSON storage implementation used in Phase 1 and offline testing.
    /// </summary>
    public sealed class LocalJsonPersistenceService : IPlayerPersistenceService
    {
        private readonly string _filePath;

        public LocalJsonPersistenceService()
        {
            _filePath = Path.Combine(Application.persistentDataPath, GameConstants.PlayerSaveFileName);
        }

        public PlayerProgressData LoadProgress()
        {
            if (!File.Exists(_filePath))
            {
                PlayerProgressData fresh = PlayerProgressData.CreateDefault();
                SaveProgress(fresh);
                return fresh;
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                PlayerProgressData loaded = JsonUtility.FromJson<PlayerProgressData>(json);
                if (loaded == null)
                {
                    return PlayerProgressData.CreateDefault();
                }

                loaded.displayName = GameSessionConfig.PlayerDisplayName;
                loaded.outfitColorHex = "#" + ColorUtility.ToHtmlStringRGB(GameSessionConfig.PlayerOutfitColor);
                return loaded;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD] Failed to read save file ({ex.Message}); creating fresh profile.");
                return PlayerProgressData.CreateDefault();
            }
        }

        public void SaveProgress(PlayerProgressData data)
        {
            if (data == null)
            {
                return;
            }

            data.lastSavedUtc = DateTime.UtcNow.ToString("O");
            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(_filePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FAKEWORLD] Failed to write player save file: {ex.Message}");
            }
        }

        public void ResetProgress()
        {
            if (File.Exists(_filePath))
            {
                File.Delete(_filePath);
            }
        }
    }

    /// <summary>
    /// Placeholder adapter documenting the future Phase 4/5 ASP.NET Core Web API + PostgreSQL integration point.
    /// Falls back cleanly to LocalJsonPersistenceService until a backend endpoint is configured.
    /// </summary>
    public sealed class BackendApiPersistenceAdapter : IPlayerPersistenceService
    {
        private readonly string _apiBaseUrl;
        private readonly LocalJsonPersistenceService _localFallback = new LocalJsonPersistenceService();

        public BackendApiPersistenceAdapter(string apiBaseUrl)
        {
            _apiBaseUrl = apiBaseUrl;
        }

        public PlayerProgressData LoadProgress()
        {
            Debug.Log($"[FAKEWORLD] Backend API persistence target '{_apiBaseUrl}' uses local cache in Phase 1.");
            return _localFallback.LoadProgress();
        }

        public void SaveProgress(PlayerProgressData data)
        {
            _localFallback.SaveProgress(data);
        }

        public void ResetProgress()
        {
            _localFallback.ResetProgress();
        }
    }
}
