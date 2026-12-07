using System;
using System.Collections.Generic;
using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Quests;
using UnityEngine;

namespace FakeWorld.NPC
{
    /// <summary>
    /// Manages all configurable NPCs (local citizens and celebrity-inspired slots) in the active city.
    /// Allows administrators to add, edit, move, activate, or deactivate NPCs dynamically without code changes.
    /// </summary>
    public sealed class NpcManager : MonoBehaviour
    {
        public static NpcManager Instance { get; private set; }

        public NpcCatalog Catalog { get; private set; }
        public string ActiveCityId { get; private set; } = GameConstants.DefaultCityId;
        public IReadOnlyList<NpcAgentController> SpawnedAgents => _spawnedAgents;

        public event Action OnNpcCatalogChanged;

        private readonly List<NpcAgentController> _spawnedAgents = new List<NpcAgentController>();
        private readonly Dictionary<string, NpcAgentController> _agentById = new Dictionary<string, NpcAgentController>();
        private Transform _npcContainer;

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
            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.OnQuestStateChanged -= RefreshAllQuestBadges;
            }

            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize(string cityId)
        {
            ActiveCityId = string.IsNullOrEmpty(cityId) ? GameConstants.DefaultCityId : cityId;

            if (_npcContainer == null)
            {
                GameObject containerGo = new GameObject("NPC_Actors");
                containerGo.transform.SetParent(transform, false);
                _npcContainer = containerGo.transform;
            }

            Catalog = ConfigRepository.GetNpcs();
            RebuildSceneNpcs();

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.OnQuestStateChanged -= RefreshAllQuestBadges;
                QuestManager.Instance.OnQuestStateChanged += RefreshAllQuestBadges;
            }
        }

        public NpcAgentController GetAgent(string npcId)
        {
            if (string.IsNullOrEmpty(npcId))
            {
                return null;
            }

            _agentById.TryGetValue(npcId, out NpcAgentController agent);
            return agent;
        }

        public NpcData GetNpcData(string npcId)
        {
            if (Catalog == null || Catalog.npcs == null)
            {
                return null;
            }

            for (int i = 0; i < Catalog.npcs.Count; i++)
            {
                if (Catalog.npcs[i].id == npcId)
                {
                    return Catalog.npcs[i];
                }
            }

            return null;
        }

        public void SetNpcActive(string npcId, bool active)
        {
            NpcData data = GetNpcData(npcId);
            if (data == null)
            {
                return;
            }

            data.isActive = active;
            if (active && string.IsNullOrEmpty(data.cityId))
            {
                data.cityId = ActiveCityId;
            }

            PersistAndSyncNpc(data);
        }

        public void MoveNpc(string npcId, Vector3 worldPos, bool assignToActiveCity = true)
        {
            NpcData data = GetNpcData(npcId);
            if (data == null)
            {
                return;
            }

            if (assignToActiveCity)
            {
                data.cityId = ActiveCityId;
            }

            data.spawnPosition = new Vector3Dto(worldPos);
            if (data.dailySchedule != null && data.dailySchedule.Count > 0)
            {
                data.dailySchedule[0].targetPosition = new Vector3Dto(worldPos);
            }

            PersistAndSyncNpc(data);
        }

        public void UpdateNpcDetails(string npcId, string newDisplayName, string newProfession, string newLocationLabel)
        {
            NpcData data = GetNpcData(npcId);
            if (data == null)
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(newDisplayName)) data.displayName = newDisplayName.Trim();
            if (!string.IsNullOrWhiteSpace(newProfession)) data.profession = newProfession.Trim();
            if (!string.IsNullOrWhiteSpace(newLocationLabel)) data.locationLabel = newLocationLabel.Trim();

            PersistAndSyncNpc(data);
        }

        public NpcData AddCustomNpc(string displayName, string profession, Vector3 spawnPos, bool isCelebritySlot, Color outfitColor)
        {
            if (Catalog == null)
            {
                Catalog = new NpcCatalog();
            }

            string id = $"npc_custom_{DateTime.UtcNow:yyyyMMddHHmmss}";
            NpcData created = new NpcData
            {
                id = id,
                displayName = string.IsNullOrWhiteSpace(displayName) ? "New Citizen" : displayName.Trim(),
                titleBadge = isCelebritySlot ? "Custom Celebrity Guest" : "Hanoi Citizen",
                archetypeReference = "Admin-Configured Character",
                profession = string.IsNullOrWhiteSpace(profession) ? "Local Guide" : profession.Trim(),
                personality = "Friendly and welcoming in FAKEWORLD.",
                cityId = ActiveCityId,
                homeCityId = ActiveCityId,
                locationLabel = "Admin Placed Location",
                isCelebritySlot = isCelebritySlot,
                usesAuthorizedLikeness = false,
                licensingStatus = "AdminCustomOriginal",
                biographicalSource = "Added dynamically via FAKEWORLD Admin NPC Panel.",
                lastVerifiedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                locationDisclaimer = "Fictional in-game placement.",
                isActive = true,
                spawnPosition = new Vector3Dto(spawnPos),
                spawnYaw = 180f,
                appearance = new NpcAppearanceData
                {
                    topColorHex = "#" + ColorUtility.ToHtmlStringRGB(outfitColor),
                    headwear = isCelebritySlot ? "None" : "Cap",
                    hasSunglasses = isCelebritySlot,
                    heldProp = isCelebritySlot ? "Microphone" : "None"
                },
                greetingLines = new List<string>
                {
                    $"Hi! I'm {displayName}, freshly configured via FAKEWORLD's live NPC system!",
                    "Administrators can move, edit, or toggle me anytime without touching code."
                },
                cityLoreLines = new List<string>
                {
                    "Welcome to Hanoi Old Quarter in FAKEWORLD!"
                }
            };

            Catalog.npcs.Add(created);
            PersistAndSyncNpc(created);
            return created;
        }

        public void ResetCatalogToDefaults()
        {
            Catalog = ConfigRepository.ResetNpcCatalogToDefaults();
            RebuildSceneNpcs();
            OnNpcCatalogChanged?.Invoke();
        }

        public void RefreshAllQuestBadges()
        {
            for (int i = 0; i < _spawnedAgents.Count; i++)
            {
                if (_spawnedAgents[i] != null)
                {
                    _spawnedAgents[i].RefreshQuestBadge();
                }
            }
        }

        private void PersistAndSyncNpc(NpcData data)
        {
            ConfigRepository.SaveNpcCatalogOverride(Catalog);
            _ = BackendApiClient.SyncAdminNpcAsync(data);

            bool shouldExistInScene = string.Equals(data.cityId, ActiveCityId, StringComparison.OrdinalIgnoreCase);
            if (_agentById.TryGetValue(data.id, out NpcAgentController existing) && existing != null)
            {
                if (shouldExistInScene)
                {
                    existing.ApplyConfig(data);
                }
                else
                {
                    existing.gameObject.SetActive(false);
                }
            }
            else if (shouldExistInScene)
            {
                SpawnAgent(data);
            }

            OnNpcCatalogChanged?.Invoke();
        }

        private void RebuildSceneNpcs()
        {
            for (int i = 0; i < _spawnedAgents.Count; i++)
            {
                if (_spawnedAgents[i] != null)
                {
                    Destroy(_spawnedAgents[i].gameObject);
                }
            }
            _spawnedAgents.Clear();
            _agentById.Clear();

            if (Catalog == null || Catalog.npcs == null)
            {
                return;
            }

            for (int i = 0; i < Catalog.npcs.Count; i++)
            {
                NpcData data = Catalog.npcs[i];
                if (data == null)
                {
                    continue;
                }

                if (string.Equals(data.cityId, ActiveCityId, StringComparison.OrdinalIgnoreCase))
                {
                    SpawnAgent(data);
                }
            }
        }

        private void SpawnAgent(NpcData data)
        {
            GameObject go = new GameObject($"NPC_{data.id}");
            go.transform.SetParent(_npcContainer, false);
            NpcAgentController agent = go.AddComponent<NpcAgentController>();
            agent.Initialize(data);

            _spawnedAgents.Add(agent);
            _agentById[data.id] = agent;
        }
    }
}
