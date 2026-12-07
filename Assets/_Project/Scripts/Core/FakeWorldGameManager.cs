using System;
using FakeWorld.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FakeWorld.Core
{
    /// <summary>
    /// Central runtime manager for player progression, rewards, UI modal state, cursor control, and save persistence.
    /// </summary>
    public sealed class FakeWorldGameManager : MonoBehaviour
    {
        public static FakeWorldGameManager Instance { get; private set; }

        public PlayerProgressData Progress { get; private set; }
        public bool IsUiModalOpen => _openModalCount > 0;

        public event Action<PlayerProgressData> OnProgressChanged;
        public event Action<string, Color> OnNotification;
        public event Action<bool> OnModalStateChanged;

        private IPlayerPersistenceService _persistence;
        private int _openModalCount;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _persistence = new LocalJsonPersistenceService();
            Progress = _persistence.LoadProgress();
            AudioListener.volume = GameSessionConfig.MasterVolume;
            SyncFromBackendAsync();
        }

        private async void SyncFromBackendAsync()
        {
            if (Progress == null || !GameSessionConfig.EnableBackendSync)
            {
                return;
            }

            PlayerProgressData remote = await BackendApiClient.FetchPlayerProgressAsync(Progress.playerId);
            if (remote != null && (remote.level > Progress.level || remote.coins > Progress.coins || remote.completedQuestIds.Count > Progress.completedQuestIds.Count))
            {
                Progress = remote;
                _persistence.SaveProgress(Progress);
                OnProgressChanged?.Invoke(Progress);
                Debug.Log("[FAKEWORLD] Synced newer player progression from PostgreSQL API.");
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SaveNow();
                Instance = null;
            }
        }

        public int GetXpRequiredForNextLevel()
        {
            return Mathf.Max(100, Progress.level * 100);
        }

        public void GrantRewards(int coins, int xp, string reason = null)
        {
            if (Progress == null)
            {
                Progress = PlayerProgressData.CreateDefault();
            }

            Progress.coins += Mathf.Max(0, coins);
            Progress.xp += Mathf.Max(0, xp);

            bool leveledUp = false;
            while (Progress.xp >= GetXpRequiredForNextLevel())
            {
                Progress.xp -= GetXpRequiredForNextLevel();
                Progress.level++;
                leveledUp = true;
            }

            SaveNow();
            OnProgressChanged?.Invoke(Progress);

            if (!string.IsNullOrEmpty(reason))
            {
                ShowNotification($"{reason} (+{coins} Coins, +{xp} XP)", new Color(0.24f, 0.82f, 0.56f));
            }

            if (leveledUp)
            {
                ShowNotification($"LEVEL UP! You reached Level {Progress.level}!", new Color(1.0f, 0.78f, 0.22f));
            }
        }

        public void RegisterLandmarkDiscovery(string landmarkId, string landmarkName)
        {
            if (Progress == null || string.IsNullOrEmpty(landmarkId))
            {
                return;
            }

            if (!Progress.discoveredLandmarks.Contains(landmarkId))
            {
                Progress.discoveredLandmarks.Add(landmarkId);
                GrantRewards(25, 20, $"Discovered {landmarkName}");
            }
        }

        public void ShowNotification(string message, Color accentColor)
        {
            Debug.Log($"[FAKEWORLD] {message}");
            OnNotification?.Invoke(message, accentColor);
        }

        public void PushUiModal()
        {
            _openModalCount++;
            UpdateCursorAndNotify();
        }

        public void PopUiModal()
        {
            _openModalCount = Mathf.Max(0, _openModalCount - 1);
            UpdateCursorAndNotify();
        }

        public void ResetUiModals()
        {
            _openModalCount = 0;
            UpdateCursorAndNotify();
        }

        public void SaveNow()
        {
            if (Progress != null && _persistence != null)
            {
                Progress.displayName = GameSessionConfig.PlayerDisplayName;
                Progress.outfitColorHex = "#" + ColorUtility.ToHtmlStringRGB(GameSessionConfig.PlayerOutfitColor);
                _persistence.SaveProgress(Progress);
                _ = BackendApiClient.SavePlayerProgressAsync(Progress);
            }
        }

        public void ReturnToMainMenu()
        {
            SaveNow();
            ResetUiModals();
            Time.timeScale = 1f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(GameConstants.MainMenuSceneName);
        }

        private void UpdateCursorAndNotify()
        {
            bool modalOpen = _openModalCount > 0;
            if (modalOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            OnModalStateChanged?.Invoke(modalOpen);
        }
    }
}
