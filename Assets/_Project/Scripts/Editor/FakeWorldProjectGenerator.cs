using System.Collections.Generic;
using System.IO;
using FakeWorld.Core;
using FakeWorld.Data;
using FakeWorld.Networking;
using FakeWorld.Player;
using FakeWorld.UI;
using FakeWorld.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
#if FAKEWORLD_URP
using UnityEngine.Rendering.Universal;
#endif
#if FAKEWORLD_NGO
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
#endif

namespace FakeWorld.Editor
{
    /// <summary>
    /// One-click Unity 6 LTS Project Setup & Asset Generator for FAKEWORLD - YOUR SECOND WORLD.
    /// Creates real URP 17 Pipeline Assets, ScriptableObjects, Player & NetworkPlayer Prefabs,
    /// NetworkPrefabsList, NetworkManager Prefab, and fully baked editable MainMenu & HanoiOldQuarter scenes.
    /// </summary>
    [InitializeOnLoad]
    public static class FakeWorldProjectGenerator
    {
        private const string SettingsDir = "Assets/_Project/Settings";
        private const string PrefabsPlayerDir = "Assets/_Project/Prefabs/Player";
        private const string PrefabsNetDir = "Assets/_Project/Prefabs/Networking";
        private const string SoCitiesDir = "Assets/_Project/ScriptableObjects/Cities";
        private const string SoNpcsDir = "Assets/_Project/ScriptableObjects/Npcs";
        private const string SoQuestsDir = "Assets/_Project/ScriptableObjects/Quests";
        private const string ScenesDir = "Assets/_Project/Scenes";

        private const string UrpAssetPath = SettingsDir + "/FakeWorld_URPAsset.asset";
        private const string RendererAssetPath = SettingsDir + "/FakeWorld_UniversalRenderer.asset";
        private const string SoloPlayerPrefabPath = PrefabsPlayerDir + "/SoloPlayer.prefab";
        private const string NetworkPlayerPrefabPath = PrefabsPlayerDir + "/NetworkPlayer.prefab";
        private const string NetPrefabsListPath = PrefabsNetDir + "/DefaultNetworkPrefabs.asset";
        private const string NetworkManagerPrefabPath = PrefabsNetDir + "/NetworkManager.prefab";
        private const string MainMenuScenePath = ScenesDir + "/MainMenu.unity";
        private const string HanoiScenePath = ScenesDir + "/HanoiOldQuarter.unity";

        static FakeWorldProjectGenerator()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(UrpAssetPath) || !File.Exists(NetworkPlayerPrefabPath))
                {
                    Debug.Log("[FAKEWORLD] First-time Unity 6 asset setup available! Run menu: FAKEWORLD -> Setup Project & Build All Assets, Prefabs & Scenes (Phase 1 + 2P Multiplayer)");
                }
            };
        }

        [MenuItem("FAKEWORLD/Setup Project & Build All Assets, Prefabs & Scenes (Phase 1 + 2P Multiplayer)", priority = 1)]
        public static void BuildFullProjectSetup()
        {
            EnsureFolders();
            SetupUrpPipelineAssets();
            GenerateScriptableObjectsFromJson();
            GameObject soloPrefab = BuildSoloPlayerPrefab();
            GameObject networkPlayerPrefab = BuildNetworkPlayerPrefab();
            GameObject networkManagerPrefab = BuildNetworkManagerPrefab(networkPlayerPrefab);

            BuildMainMenuScene();
            BuildHanoiScene(networkManagerPrefab);
            ConfigureEditorBuildSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

            Debug.Log($"[FAKEWORLD] Setup complete! Created URP 17 assets, ScriptableObjects, '{soloPrefab.name}', '{networkPlayerPrefab.name}', '{networkManagerPrefab?.name ?? "None"}', MainMenu.unity, and HanoiOldQuarter.unity.");
            EditorUtility.DisplayDialog(
                "FAKEWORLD - Setup Complete",
                "Unity 6 URP Pipeline Assets, ScriptableObjects, SoloPlayer & NetworkPlayer Prefabs, NetworkManager, and MainMenu + HanoiOldQuarter scenes have been built and configured!\n\nPress Play in MainMenu to test Solo or 2-Player Multiplayer.",
                "Awesome!");
        }

        [MenuItem("FAKEWORLD/Open MainMenu Scene", priority = 20)]
        public static void OpenMainMenuScene()
        {
            if (File.Exists(MainMenuScenePath))
            {
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);
            }
        }

        [MenuItem("FAKEWORLD/Open HanoiOldQuarter Scene", priority = 21)]
        public static void OpenHanoiScene()
        {
            if (File.Exists(HanoiScenePath))
            {
                EditorSceneManager.OpenScene(HanoiScenePath, OpenSceneMode.Single);
            }
        }

        private static void EnsureFolders()
        {
            string[] folders =
            {
                "Assets/_Project",
                SettingsDir,
                "Assets/_Project/Prefabs",
                PrefabsPlayerDir,
                PrefabsNetDir,
                "Assets/_Project/ScriptableObjects",
                SoCitiesDir,
                SoNpcsDir,
                SoQuestsDir,
                "Assets/_Project/Materials",
                ScenesDir
            };

            foreach (string path in folders)
            {
                if (!Directory.Exists(path))
                {
                    Directory.CreateDirectory(path);
                }
            }

            AssetDatabase.Refresh();
        }

        private static void SetupUrpPipelineAssets()
        {
#if FAKEWORLD_URP
            UniversalRendererData rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                rendererData.name = "FakeWorld_UniversalRenderer";
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }

            UniversalRenderPipelineAsset urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                urpAsset.name = "FakeWorld_URPAsset";
                urpAsset.shadowDistance = 75f;
                urpAsset.shadowCascadeCount = 2;
                urpAsset.msaaSampleCount = 4;
                AssetDatabase.CreateAsset(urpAsset, UrpAssetPath);
            }

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            EditorUtility.SetDirty(urpAsset);
            Debug.Log($"[FAKEWORLD] Assigned Unity 6 URP 17 Pipeline Asset: {UrpAssetPath}");
#else
            Debug.LogWarning("[FAKEWORLD] URP package symbol FAKEWORLD_URP is not active yet. Ensure com.unity.render-pipelines.universal is resolved.");
#endif
        }

        private static void GenerateScriptableObjectsFromJson()
        {
            CityCatalog cities = ConfigRepository.GetCities(forceReload: true);
            if (cities != null && cities.cities != null)
            {
                foreach (CityData c in cities.cities)
                {
                    string assetPath = $"{SoCitiesDir}/City_{c.id}.asset";
                    CityDefinitionSO so = AssetDatabase.LoadAssetAtPath<CityDefinitionSO>(assetPath);
                    if (so == null)
                    {
                        so = ScriptableObject.CreateInstance<CityDefinitionSO>();
                        AssetDatabase.CreateAsset(so, assetPath);
                    }
                    so.data = c;
                    EditorUtility.SetDirty(so);
                }
            }

            NpcCatalog npcs = ConfigRepository.GetNpcs(forceReload: true);
            if (npcs != null && npcs.npcs != null)
            {
                foreach (NpcData n in npcs.npcs)
                {
                    string assetPath = $"{SoNpcsDir}/Npc_{n.id}.asset";
                    NpcProfileSO so = AssetDatabase.LoadAssetAtPath<NpcProfileSO>(assetPath);
                    if (so == null)
                    {
                        so = ScriptableObject.CreateInstance<NpcProfileSO>();
                        AssetDatabase.CreateAsset(so, assetPath);
                    }
                    so.data = n;
                    EditorUtility.SetDirty(so);
                }
            }

            QuestCatalog quests = ConfigRepository.GetQuests(forceReload: true);
            if (quests != null && quests.quests != null)
            {
                foreach (QuestData q in quests.quests)
                {
                    string assetPath = $"{SoQuestsDir}/Quest_{q.id}.asset";
                    QuestDefinitionSO so = AssetDatabase.LoadAssetAtPath<QuestDefinitionSO>(assetPath);
                    if (so == null)
                    {
                        so = ScriptableObject.CreateInstance<QuestDefinitionSO>();
                        AssetDatabase.CreateAsset(so, assetPath);
                    }
                    so.data = q;
                    EditorUtility.SetDirty(so);
                }
            }
        }

        private static GameObject BuildSoloPlayerPrefab()
        {
            GameObject temp = new GameObject("SoloPlayer");
            temp.tag = "Player";
            CharacterController cc = temp.AddComponent<CharacterController>();
            cc.height = 1.74f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.87f, 0f);

            temp.AddComponent<ThirdPersonPlayerController>();
            ProceduralCharacterAnimator anim = temp.AddComponent<ProceduralCharacterAnimator>();
            temp.AddComponent<PlayerInteractionScanner>();

            CharacterVisualRig rig = StylizedCharacterMeshBuilder.BuildAvatar(
                temp.transform,
                new NpcAppearanceData { topColorHex = "#38B6FF", bottomColorHex = "#29354D", accentColorHex = "#FFD166" },
                "Explorer",
                new Color(0.55f, 0.96f, 1.0f),
                addBackpack: true);
            anim.BindRig(rig);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, SoloPlayerPrefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject BuildNetworkPlayerPrefab()
        {
            GameObject temp = new GameObject("NetworkPlayer");
            temp.tag = "Player";

            CharacterController cc = temp.AddComponent<CharacterController>();
            cc.height = 1.74f;
            cc.radius = 0.34f;
            cc.center = new Vector3(0f, 0.87f, 0f);

#if FAKEWORLD_NGO
            temp.AddComponent<NetworkObject>();
            OwnerNetworkTransform netTransform = temp.AddComponent<OwnerNetworkTransform>();
            netTransform.SyncScaleX = false;
            netTransform.SyncScaleY = false;
            netTransform.SyncScaleZ = false;
#endif
            temp.AddComponent<ThirdPersonPlayerController>();
            ProceduralCharacterAnimator anim = temp.AddComponent<ProceduralCharacterAnimator>();
            temp.AddComponent<PlayerInteractionScanner>();
            temp.AddComponent<NetworkPlayerAvatar>();

            CharacterVisualRig rig = StylizedCharacterMeshBuilder.BuildAvatar(
                temp.transform,
                new NpcAppearanceData { topColorHex = "#38B6FF", bottomColorHex = "#29354D", accentColorHex = "#FFD166" },
                "Player",
                new Color(0.55f, 0.96f, 1.0f),
                addBackpack: true);
            anim.BindRig(rig);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, NetworkPlayerPrefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
        }

        private static GameObject BuildNetworkManagerPrefab(GameObject networkPlayerPrefab)
        {
#if FAKEWORLD_NGO
            NetworkPrefabsList prefabsList = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(NetPrefabsListPath);
            if (prefabsList == null)
            {
                prefabsList = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(prefabsList, NetPrefabsListPath);
            }

            bool alreadyRegistered = false;
            foreach (NetworkPrefab np in prefabsList.PrefabList)
            {
                if (np.Prefab == networkPlayerPrefab)
                {
                    alreadyRegistered = true;
                    break;
                }
            }

            if (!alreadyRegistered && networkPlayerPrefab != null)
            {
                prefabsList.Add(new NetworkPrefab { Prefab = networkPlayerPrefab });
                EditorUtility.SetDirty(prefabsList);
            }

            GameObject temp = new GameObject("NetworkManager");
            NetworkManager nm = temp.AddComponent<NetworkManager>();
            UnityTransport utp = temp.AddComponent<UnityTransport>();
            utp.SetConnectionData("127.0.0.1", GameConstants.DefaultServerPort);

            if (nm.NetworkConfig == null)
            {
                nm.NetworkConfig = new NetworkConfig();
            }

            nm.NetworkConfig.PlayerPrefab = networkPlayerPrefab;
            nm.NetworkConfig.NetworkTransport = utp;
            nm.NetworkConfig.EnableSceneManagement = false;

            // Wire NetworkPrefabsList cleanly via SerializedObject for NGO 1.8+ and 2.x compatibility
            SerializedObject nmSo = new SerializedObject(nm);
            SerializedProperty listsProp = nmSo.FindProperty("NetworkConfig.Prefabs.NetworkPrefabsLists");
            if (listsProp != null && listsProp.isArray)
            {
                listsProp.ClearArray();
                listsProp.InsertArrayElementAtIndex(0);
                listsProp.GetArrayElementAtIndex(0).objectReferenceValue = prefabsList;
                nmSo.ApplyModifiedPropertiesWithoutUndo();
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(temp, NetworkManagerPrefabPath);
            Object.DestroyImmediate(temp);
            return prefab;
#else
            return null;
#endif
        }

        private static void BuildMainMenuScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.74f, 0.96f);
            camGo.AddComponent<AudioListener>();

            GameObject sunGo = new GameObject("MenuSunLight");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
            sun.intensity = 1.35f;

            GameObject menuBoot = new GameObject("MainMenuBootstrap");
            menuBoot.AddComponent<MainMenuController>();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static void BuildHanoiScene(GameObject networkManagerPrefab)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.45f, 0.78f, 0.98f);
            cam.farClipPlane = 240f;
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<ThirdPersonCameraController>();

            GameObject sunGo = new GameObject("Directional Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(52f, 38f, 0f);
            sun.intensity = 1.35f;

            GameObject dayNightGo = new GameObject("DayNightCycle");
            DayNightCycleController dayNight = dayNightGo.AddComponent<DayNightCycleController>();
            dayNight.Initialize(sun);

            GameObject cityRoot = new GameObject("HanoiCityRoot");
            HanoiCityBuilder cityBuilder = cityRoot.AddComponent<HanoiCityBuilder>();
            cityBuilder.BuildCity(dayNight);

            if (networkManagerPrefab != null)
            {
                PrefabUtility.InstantiatePrefab(networkManagerPrefab);
            }

            GameObject bootGo = new GameObject("HanoiSceneBootstrap");
            bootGo.AddComponent<CitySceneBootstrap>();

            EditorSceneManager.SaveScene(scene, HanoiScenePath);
        }

        private static void ConfigureEditorBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(HanoiScenePath, true)
            };
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
