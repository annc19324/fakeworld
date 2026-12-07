using System;
using System.Collections.Generic;
using System.IO;
using FakeWorld.Core;
using UnityEngine;

namespace FakeWorld.Data
{
    /// <summary>
    /// Central configuration repository supporting JSON (StreamingAssets, persistent overrides, Resources)
    /// and optional ScriptableObject merging so admins and designers can update content without code edits.
    /// </summary>
    public static class ConfigRepository
    {
        private static CityCatalog _cityCatalog;
        private static NpcCatalog _npcCatalog;
        private static QuestCatalog _questCatalog;

        public static string NpcOverridePath => Path.Combine(Application.persistentDataPath, "Config", GameConstants.NpcOverrideFileName);

        public static CityCatalog GetCities(bool forceReload = false)
        {
            if (_cityCatalog != null && !forceReload)
            {
                return _cityCatalog;
            }

            string json = LoadConfigJson(GameConstants.CitiesConfigFile, null);
            _cityCatalog = string.IsNullOrWhiteSpace(json)
                ? new CityCatalog()
                : JsonUtility.FromJson<CityCatalog>(json) ?? new CityCatalog();

            return _cityCatalog;
        }

        public static NpcCatalog GetNpcs(bool forceReload = false)
        {
            if (_npcCatalog != null && !forceReload)
            {
                return _npcCatalog;
            }

            string json = LoadConfigJson(GameConstants.NpcsConfigFile, NpcOverridePath);
            _npcCatalog = string.IsNullOrWhiteSpace(json)
                ? new NpcCatalog()
                : JsonUtility.FromJson<NpcCatalog>(json) ?? new NpcCatalog();

            MergeNpcScriptableObjects(_npcCatalog);
            return _npcCatalog;
        }

        public static QuestCatalog GetQuests(bool forceReload = false)
        {
            if (_questCatalog != null && !forceReload)
            {
                return _questCatalog;
            }

            string json = LoadConfigJson(GameConstants.QuestsConfigFile, null);
            _questCatalog = string.IsNullOrWhiteSpace(json)
                ? new QuestCatalog()
                : JsonUtility.FromJson<QuestCatalog>(json) ?? new QuestCatalog();

            MergeQuestScriptableObjects(_questCatalog);
            return _questCatalog;
        }

        /// <summary>
        /// Persists admin NPC changes (add, edit, move, activate, deactivate) to persistentDataPath
        /// without requiring a rebuild or code modification.
        /// </summary>
        public static void SaveNpcCatalogOverride(NpcCatalog catalog)
        {
            if (catalog == null)
            {
                return;
            }

            catalog.lastConfigUpdated = DateTime.UtcNow.ToString("yyyy-MM-dd");
            _npcCatalog = catalog;

            try
            {
                string dir = Path.GetDirectoryName(NpcOverridePath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string json = JsonUtility.ToJson(catalog, true);
                File.WriteAllText(NpcOverridePath, json);
                Debug.Log($"[FAKEWORLD] Saved NPC catalog override to {NpcOverridePath}");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[FAKEWORLD] Failed to save NPC catalog override: {ex.Message}");
            }
        }

        /// <summary>
        /// Clears runtime admin overrides and restores shipped StreamingAssets/Resources defaults.
        /// </summary>
        public static NpcCatalog ResetNpcCatalogToDefaults()
        {
            try
            {
                if (File.Exists(NpcOverridePath))
                {
                    File.Delete(NpcOverridePath);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[FAKEWORLD] Could not delete NPC override file: {ex.Message}");
            }

            _npcCatalog = null;
            return GetNpcs(forceReload: true);
        }

        private static string LoadConfigJson(string configBaseName, string overrideFilePath)
        {
            // 1. Runtime Admin Override (persistentDataPath)
            if (!string.IsNullOrEmpty(overrideFilePath) && File.Exists(overrideFilePath))
            {
                try
                {
                    return File.ReadAllText(overrideFilePath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[FAKEWORLD] Failed reading override {overrideFilePath}: {ex.Message}");
                }
            }

            // 2. StreamingAssets/Config/*.json (Desktop & Unity Editor live-editable JSON)
            string streamingPath = Path.Combine(Application.streamingAssetsPath, "Config", $"{configBaseName}.json");
            if (!streamingPath.Contains("://") && File.Exists(streamingPath))
            {
                try
                {
                    return File.ReadAllText(streamingPath);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[FAKEWORLD] Failed reading StreamingAssets {streamingPath}: {ex.Message}");
                }
            }

            // 3. Resources/Config/* (Guaranteed synchronous load on Android APK & all platforms)
            TextAsset resourceAsset = Resources.Load<TextAsset>($"Config/{configBaseName}");
            if (resourceAsset != null)
            {
                return resourceAsset.text;
            }

            Debug.LogWarning($"[FAKEWORLD] Config '{configBaseName}' was not found in persistentDataPath, StreamingAssets, or Resources.");
            return string.Empty;
        }

        private static void MergeNpcScriptableObjects(NpcCatalog catalog)
        {
            NpcProfileSO[] scriptableProfiles = Resources.LoadAll<NpcProfileSO>("NpcProfiles");
            if (scriptableProfiles == null || scriptableProfiles.Length == 0)
            {
                return;
            }

            Dictionary<string, int> indexById = new Dictionary<string, int>();
            for (int i = 0; i < catalog.npcs.Count; i++)
            {
                if (!string.IsNullOrEmpty(catalog.npcs[i].id))
                {
                    indexById[catalog.npcs[i].id] = i;
                }
            }

            foreach (NpcProfileSO profile in scriptableProfiles)
            {
                if (profile == null || profile.data == null || string.IsNullOrEmpty(profile.data.id))
                {
                    continue;
                }

                if (indexById.TryGetValue(profile.data.id, out int existingIdx))
                {
                    catalog.npcs[existingIdx] = profile.data;
                }
                else
                {
                    indexById[profile.data.id] = catalog.npcs.Count;
                    catalog.npcs.Add(profile.data);
                }
            }
        }

        private static void MergeQuestScriptableObjects(QuestCatalog catalog)
        {
            QuestDefinitionSO[] scriptableQuests = Resources.LoadAll<QuestDefinitionSO>("Quests");
            if (scriptableQuests == null || scriptableQuests.Length == 0)
            {
                return;
            }

            Dictionary<string, int> indexById = new Dictionary<string, int>();
            for (int i = 0; i < catalog.quests.Count; i++)
            {
                if (!string.IsNullOrEmpty(catalog.quests[i].id))
                {
                    indexById[catalog.quests[i].id] = i;
                }
            }

            foreach (QuestDefinitionSO questSo in scriptableQuests)
            {
                if (questSo == null || questSo.data == null || string.IsNullOrEmpty(questSo.data.id))
                {
                    continue;
                }

                if (indexById.TryGetValue(questSo.data.id, out int existingIdx))
                {
                    catalog.quests[existingIdx] = questSo.data;
                }
                else
                {
                    indexById[questSo.data.id] = catalog.quests.Count;
                    catalog.quests.Add(questSo.data);
                }
            }
        }
    }
}
