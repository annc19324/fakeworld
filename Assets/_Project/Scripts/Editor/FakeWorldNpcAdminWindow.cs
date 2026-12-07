using System;
using System.IO;
using FakeWorld.Data;
using UnityEditor;
using UnityEngine;

namespace FakeWorld.Editor
{
    /// <summary>
    /// Unity Editor Admin Window allowing designers and administrators to add, edit, move,
    /// activate, or deactivate local and celebrity-inspired NPCs, review biographical verification metadata,
    /// and sync directly to StreamingAssets, Resources, and ScriptableObjects without rewriting code.
    /// </summary>
    public sealed class FakeWorldNpcAdminWindow : EditorWindow
    {
        private NpcCatalog _catalog;
        private int _selectedIndex;
        private Vector2 _listScroll;
        private Vector2 _inspectorScroll;

        private const string StreamingNpcPath = "Assets/StreamingAssets/Config/npcs.json";
        private const string ResourcesNpcPath = "Assets/Resources/Config/npcs.json";
        private const string SoNpcsDir = "Assets/_Project/ScriptableObjects/Npcs";

        [MenuItem("FAKEWORLD/Open NPC & Celebrity Admin Window", priority = 30)]
        public static void ShowWindow()
        {
            FakeWorldNpcAdminWindow win = GetWindow<FakeWorldNpcAdminWindow>("FAKEWORLD NPC Admin");
            win.minSize = new Vector2(820f, 540f);
            win.LoadFromDisk();
        }

        private void OnEnable()
        {
            LoadFromDisk();
        }

        private void LoadFromDisk()
        {
            if (File.Exists(StreamingNpcPath))
            {
                string json = File.ReadAllText(StreamingNpcPath);
                _catalog = JsonUtility.FromJson<NpcCatalog>(json) ?? new NpcCatalog();
            }
            else
            {
                _catalog = ConfigRepository.GetNpcs(forceReload: true);
            }

            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, (_catalog.npcs?.Count ?? 1) - 1));
        }

        private void SaveAllTargets()
        {
            if (_catalog == null)
            {
                return;
            }

            _catalog.lastConfigUpdated = DateTime.UtcNow.ToString("yyyy-MM-dd");
            string json = JsonUtility.ToJson(_catalog, true);

            Directory.CreateDirectory(Path.GetDirectoryName(StreamingNpcPath));
            Directory.CreateDirectory(Path.GetDirectoryName(ResourcesNpcPath));
            Directory.CreateDirectory(SoNpcsDir);

            File.WriteAllText(StreamingNpcPath, json);
            File.WriteAllText(ResourcesNpcPath, json);

            foreach (NpcData npc in _catalog.npcs)
            {
                if (string.IsNullOrEmpty(npc.id))
                {
                    continue;
                }

                string assetPath = $"{SoNpcsDir}/Npc_{npc.id}.asset";
                NpcProfileSO so = AssetDatabase.LoadAssetAtPath<NpcProfileSO>(assetPath);
                if (so == null)
                {
                    so = CreateInstance<NpcProfileSO>();
                    AssetDatabase.CreateAsset(so, assetPath);
                }

                so.data = npc;
                EditorUtility.SetDirty(so);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FAKEWORLD Admin] Synced NPC catalog to StreamingAssets, Resources, and ScriptableObjects.");
        }

        private void OnGUI()
        {
            if (_catalog == null)
            {
                LoadFromDisk();
            }

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            if (GUILayout.Button("Reload JSON", EditorStyles.toolbarButton, GUILayout.Width(100f)))
            {
                LoadFromDisk();
            }
            if (GUILayout.Button("+ Add New NPC", EditorStyles.toolbarButton, GUILayout.Width(115f)))
            {
                AddNewNpc();
            }
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Save JSON + Sync ScriptableObjects", EditorStyles.toolbarButton, GUILayout.Width(240f)))
            {
                SaveAllTargets();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            // Left roster list
            EditorGUILayout.BeginVertical(GUILayout.Width(290f));
            EditorGUILayout.LabelField($"Configured NPCs ({_catalog.npcs.Count})", EditorStyles.boldLabel);
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, "box");
            for (int i = 0; i < _catalog.npcs.Count; i++)
            {
                NpcData n = _catalog.npcs[i];
                string prefix = n.isActive ? "[ON] " : "[OFF] ";
                string star = n.isCelebritySlot ? "* " : string.Empty;
                GUI.backgroundColor = i == _selectedIndex ? new Color(0.45f, 0.78f, 1f) : Color.white;
                if (GUILayout.Button($"{prefix}{star}{n.displayName} ({n.cityId})", GUILayout.Height(28f)))
                {
                    _selectedIndex = i;
                }
            }
            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            // Right inspector
            EditorGUILayout.BeginVertical();
            _inspectorScroll = EditorGUILayout.BeginScrollView(_inspectorScroll, "box");
            if (_catalog.npcs.Count > 0 && _selectedIndex < _catalog.npcs.Count)
            {
                DrawNpcInspector(_catalog.npcs[_selectedIndex]);
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawNpcInspector(NpcData npc)
        {
            EditorGUILayout.LabelField("Core Identity", EditorStyles.boldLabel);
            npc.id = EditorGUILayout.TextField("ID", npc.id);
            npc.displayName = EditorGUILayout.TextField("Display Name", npc.displayName);
            npc.titleBadge = EditorGUILayout.TextField("Title Badge", npc.titleBadge);
            npc.profession = EditorGUILayout.TextField("Profession", npc.profession);
            npc.personality = EditorGUILayout.TextField("Personality", npc.personality);
            npc.isActive = EditorGUILayout.Toggle("Is Active In Game", npc.isActive);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("World Location & Placement", EditorStyles.boldLabel);
            npc.cityId = EditorGUILayout.TextField("Assigned City ID", npc.cityId);
            npc.homeCityId = EditorGUILayout.TextField("Home City ID", npc.homeCityId);
            npc.locationLabel = EditorGUILayout.TextField("Location Label", npc.locationLabel);

            Vector3 pos = EditorGUILayout.Vector3Field("Spawn Position", npc.spawnPosition.ToVector3());
            npc.spawnPosition = new Vector3Dto(pos);
            npc.spawnYaw = EditorGUILayout.FloatField("Spawn Yaw", npc.spawnYaw);

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Celebrity Compliance & Biographical Sources (Section 4)", EditorStyles.boldLabel);
            npc.isCelebritySlot = EditorGUILayout.Toggle("Is Celebrity Slot", npc.isCelebritySlot);
            npc.archetypeReference = EditorGUILayout.TextField("Archetype Reference", npc.archetypeReference);
            npc.usesAuthorizedLikeness = EditorGUILayout.Toggle("Uses Authorized Likeness", npc.usesAuthorizedLikeness);
            npc.licensingStatus = EditorGUILayout.TextField("Licensing Status", npc.licensingStatus);
            npc.lastVerifiedDate = EditorGUILayout.TextField("Last Verified Date", npc.lastVerifiedDate);
            EditorGUILayout.LabelField("Biographical Source:");
            npc.biographicalSource = EditorGUILayout.TextArea(npc.biographicalSource ?? string.Empty, GUILayout.Height(46f));
            EditorGUILayout.LabelField("Location Disclaimer:");
            npc.locationDisclaimer = EditorGUILayout.TextArea(npc.locationDisclaimer ?? string.Empty, GUILayout.Height(36f));

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("Stylized 3D Appearance", EditorStyles.boldLabel);
            npc.appearance ??= new NpcAppearanceData();
            npc.appearance.topColorHex = EditorGUILayout.TextField("Outfit Top Hex", npc.appearance.topColorHex);
            npc.appearance.bottomColorHex = EditorGUILayout.TextField("Outfit Bottom Hex", npc.appearance.bottomColorHex);
            npc.appearance.headwear = EditorGUILayout.TextField("Headwear (None/ConicalHat/Cap/Beanie)", npc.appearance.headwear);
            npc.appearance.heldProp = EditorGUILayout.TextField("Held Prop (None/Microphone/CoffeeCup/Lantern/Camera/Clipboard)", npc.appearance.heldProp);
            npc.appearance.hasSunglasses = EditorGUILayout.Toggle("Sunglasses", npc.appearance.hasSunglasses);

            EditorGUILayout.Space(12f);
            GUI.backgroundColor = new Color(0.95f, 0.42f, 0.42f);
            if (GUILayout.Button("Remove Selected NPC", GUILayout.Height(30f)))
            {
                if (EditorUtility.DisplayDialog("Remove NPC", $"Delete '{npc.displayName}' from catalog?", "Delete", "Cancel"))
                {
                    _catalog.npcs.RemoveAt(_selectedIndex);
                    _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, _catalog.npcs.Count - 1));
                }
            }
            GUI.backgroundColor = Color.white;
        }

        private void AddNewNpc()
        {
            NpcData fresh = new NpcData
            {
                id = $"npc_new_{DateTime.UtcNow:HHmmss}",
                displayName = "New Character",
                titleBadge = "Hanoi Resident",
                archetypeReference = "Original Character",
                profession = "Merchant",
                personality = "Friendly and upbeat.",
                cityId = "hanoi",
                homeCityId = "hanoi",
                locationLabel = "Hoan Kiem Promenade",
                isActive = true,
                lastVerifiedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                biographicalSource = "Original fictional character created in Unity Editor.",
                locationDisclaimer = "Fictional in-game character.",
                spawnPosition = new Vector3Dto(new Vector3(0f, 0f, -12f)),
                appearance = new NpcAppearanceData()
            };
            fresh.greetingLines.Add("Xin chao! Welcome to FAKEWORLD!");
            _catalog.npcs.Add(fresh);
            _selectedIndex = _catalog.npcs.Count - 1;
        }
    }
}
