using System.Collections.Generic;
using FakeWorld.Core;
using UnityEngine;

namespace FakeWorld.World
{
    /// <summary>
    /// Constructs the stylized Vietnamese-inspired Phase 1 city: Hanoi - Old Quarter & Hoan Kiem Promenade.
    /// Works identically in Unity Editor baking (FakeWorldProjectGenerator) and runtime bootstrap mode.
    /// </summary>
    public sealed class HanoiCityBuilder : MonoBehaviour
    {
        public Vector3 SoloSpawnPosition { get; private set; } = new Vector3(-6.5f, 0.1f, -18.5f);
        public Vector3[] MultiplayerSpawnPoints { get; private set; } =
        {
            new Vector3(-6.5f, 0.1f, -18.5f),
            new Vector3(-3.2f, 0.1f, -18.5f)
        };

        public List<Vector3> LanternPositions { get; } = new List<Vector3>();

        private Transform _worldRoot;
        private DayNightCycleController _dayNight;

        public GameObject BuildCity(DayNightCycleController dayNightController)
        {
            _dayNight = dayNightController;

            Transform existing = transform.Find("HanoiOldQuarter_World");
            if (existing != null)
            {
                SafeDestroy(existing.gameObject);
            }

            GameObject root = new GameObject("HanoiOldQuarter_World");
            root.transform.SetParent(transform, false);
            _worldRoot = root.transform;
            LanternPositions.Clear();

            BuildGroundRoadsAndSidewalks();
            BuildHoanKiemLakeAndLandmarks();
            BuildOldQuarterTubeHouses();
            BuildSidewalkCafeCorner();
            BuildLakesideMusicPavilion();
            BuildWelcomeArchGate();
            BuildLanternGarlands();
            BuildTreesBenchesAndLamps();
            BuildCollectibleLanterns();
            BuildLandmarkTriggers();
            BuildSpawnMarkers();

            return root;
        }

        private void BuildGroundRoadsAndSidewalks()
        {
            Transform group = CreateGroup("Ground_Roads_Sidewalks");

            Material grassMat = StylizedMaterialFactory.GetColor(new Color(0.42f, 0.72f, 0.40f), 0.12f);
            Material parkPavingMat = StylizedMaterialFactory.GetColor(new Color(0.89f, 0.84f, 0.74f), 0.18f);
            Material outerSidewalkMat = StylizedMaterialFactory.GetColor(new Color(0.84f, 0.79f, 0.71f), 0.16f);
            Material asphaltMat = StylizedMaterialFactory.GetColor(new Color(0.24f, 0.26f, 0.30f), 0.20f);
            Material stripeMat = StylizedMaterialFactory.GetColor(new Color(0.96f, 0.96f, 0.94f), 0.22f);
            Material curbMat = StylizedMaterialFactory.GetColor(new Color(0.70f, 0.68f, 0.65f), 0.2f);

            // Base terrain block
            CreateBox("BaseGround", group, new Vector3(0f, -0.5f, 0f), new Vector3(88f, 1.0f, 88f), grassMat, true);

            // Outer district sidewalk apron
            CreateBox("OuterSidewalk", group, new Vector3(0f, 0.01f, 0f), new Vector3(72f, 0.04f, 72f), outerSidewalkMat, false);

            // Asphalt boulevard loop (4 straight road ribbons)
            CreateBox("Road_North", group, new Vector3(0f, 0.03f, 17.0f), new Vector3(39.5f, 0.04f, 5.4f), asphaltMat, false);
            CreateBox("Road_South", group, new Vector3(0f, 0.03f, -17.0f), new Vector3(39.5f, 0.04f, 5.4f), asphaltMat, false);
            CreateBox("Road_West", group, new Vector3(-17.0f, 0.03f, 0f), new Vector3(5.4f, 0.04f, 39.5f), asphaltMat, false);
            CreateBox("Road_East", group, new Vector3(17.0f, 0.03f, 0f), new Vector3(5.4f, 0.04f, 39.5f), asphaltMat, false);

            // Central Hoan Kiem Park stone promenade
            CreateBox("InnerPromenade", group, new Vector3(0f, 0.05f, 0f), new Vector3(28.4f, 0.06f, 28.4f), parkPavingMat, false);

            // Dashed road lines
            for (float pos = -12f; pos <= 12f; pos += 4f)
            {
                CreateBox("DashN", group, new Vector3(pos, 0.055f, 17.0f), new Vector3(2.0f, 0.01f, 0.22f), stripeMat, false);
                CreateBox("DashS", group, new Vector3(pos, 0.055f, -17.0f), new Vector3(2.0f, 0.01f, 0.22f), stripeMat, false);
                CreateBox("DashW", group, new Vector3(-17.0f, 0.055f, pos), new Vector3(0.22f, 0.01f, 2.0f), stripeMat, false);
                CreateBox("DashE", group, new Vector3(17.0f, 0.055f, pos), new Vector3(0.22f, 0.01f, 2.0f), stripeMat, false);
            }

            // Zebra crosswalks connecting park promenade to all 4 districts
            BuildCrosswalk(group, new Vector3(-6.5f, 0.056f, -17.0f), true, stripeMat);
            BuildCrosswalk(group, new Vector3(0.0f, 0.056f, 17.0f), true, stripeMat);
            BuildCrosswalk(group, new Vector3(-17.0f, 0.056f, -2.0f), false, stripeMat);
            BuildCrosswalk(group, new Vector3(17.0f, 0.056f, 5.5f), false, stripeMat);

            // Decorative low perimeter fence/curb marking world boundary
            CreateBox("BorderN", group, new Vector3(0f, 0.35f, 36.2f), new Vector3(73f, 0.7f, 0.6f), curbMat, true);
            CreateBox("BorderS", group, new Vector3(0f, 0.35f, -36.2f), new Vector3(73f, 0.7f, 0.6f), curbMat, true);
            CreateBox("BorderW", group, new Vector3(-36.2f, 0.35f, 0f), new Vector3(0.6f, 0.7f, 73f), curbMat, true);
            CreateBox("BorderE", group, new Vector3(36.2f, 0.35f, 0f), new Vector3(0.6f, 0.7f, 73f), curbMat, true);
        }

        private void BuildHoanKiemLakeAndLandmarks()
        {
            Transform group = CreateGroup("HoanKiem_Lake_And_Landmarks");

            Material waterMat = StylizedMaterialFactory.GetWaterMaterial(new Color(0.11f, 0.64f, 0.59f));
            Material stoneMat = StylizedMaterialFactory.GetColor(new Color(0.76f, 0.74f, 0.69f), 0.18f);
            Material grassMat = StylizedMaterialFactory.GetColor(new Color(0.36f, 0.70f, 0.35f), 0.14f);
            Material towerWallMat = StylizedMaterialFactory.GetColor(new Color(0.86f, 0.79f, 0.62f), 0.16f);
            Material darkArchMat = StylizedMaterialFactory.GetColor(new Color(0.24f, 0.22f, 0.20f), 0.15f);
            Material tileRoofMat = StylizedMaterialFactory.GetColor(new Color(0.74f, 0.26f, 0.18f), 0.22f);
            Material scarletMat = StylizedMaterialFactory.GetColor(new Color(0.86f, 0.16f, 0.16f), 0.35f);
            Material goldMat = StylizedMaterialFactory.GetColor(new Color(0.98f, 0.78f, 0.24f), 0.45f);
            Material deckWoodMat = StylizedMaterialFactory.GetColor(new Color(0.58f, 0.34f, 0.20f), 0.25f);

            // Shimmering Emerald Lake basin (slightly elevated rim with water plane inside)
            CreateBox("LakeWaterSurface", group, new Vector3(0f, 0.10f, 0f), new Vector3(17.6f, 0.08f, 13.6f), waterMat, false);

            // Stone embankment framing lake (leaving East-South opening for Scarlet Bridge!)
            CreateBox("LakeWall_North", group, new Vector3(0f, 0.28f, 7.0f), new Vector3(18.6f, 0.48f, 0.7f), stoneMat, true);
            CreateBox("LakeWall_South", group, new Vector3(0f, 0.28f, -7.0f), new Vector3(18.6f, 0.48f, 0.7f), stoneMat, true);
            CreateBox("LakeWall_West", group, new Vector3(-9.0f, 0.28f, 0f), new Vector3(0.7f, 0.48f, 14.6f), stoneMat, true);
            // East embankment split around Scarlet Bridge entrance at z = -3.0
            CreateBox("LakeWall_EastNorth", group, new Vector3(9.0f, 0.28f, 2.75f), new Vector3(0.7f, 0.48f, 8.6f), stoneMat, true);
            CreateBox("LakeWall_EastSouth", group, new Vector3(9.0f, 0.28f, -5.85f), new Vector3(0.7f, 0.48f, 2.3f), stoneMat, true);

            // Invisible barrier over open water (except bridge/pavilion corridor) so players stay dry on shore/bridge
            CreateInvisibleBlocker(group, "WaterGuard_West", new Vector3(-4.2f, 0.7f, 0f), new Vector3(9.2f, 1.4f, 13.4f));
            CreateInvisibleBlocker(group, "WaterGuard_NorthEast", new Vector3(4.2f, 0.7f, 3.3f), new Vector3(9.0f, 1.4f, 6.8f));

            // --- TURTLE TOWER (Thap Rua) ON GRASSY ISLET ---
            Transform islet = CreateGroup("TurtleTower_Islet", group);
            islet.localPosition = new Vector3(-3.2f, 0.12f, 1.0f);
            CreateCylinder("GrassIsletBase", islet, new Vector3(0f, 0.15f, 0f), new Vector3(5.2f, 0.26f, 4.4f), grassMat, false);
            CreateCylinder("IsletRockRing", islet, new Vector3(0f, 0.04f, 0f), new Vector3(5.6f, 0.14f, 4.8f), stoneMat, false);

            // Tier 1
            CreateBox("TowerTier1", islet, new Vector3(0f, 1.05f, 0f), new Vector3(2.4f, 1.55f, 2.0f), towerWallMat, false);
            CreateBox("TowerArchFront1", islet, new Vector3(0f, 0.85f, 1.01f), new Vector3(0.65f, 0.95f, 0.06f), darkArchMat, false);
            CreateBox("TowerArchBack1", islet, new Vector3(0f, 0.85f, -1.01f), new Vector3(0.65f, 0.95f, 0.06f), darkArchMat, false);
            CreateBox("TowerEave1", islet, new Vector3(0f, 1.88f, 0f), new Vector3(2.85f, 0.18f, 2.45f), tileRoofMat, false);

            // Tier 2
            CreateBox("TowerTier2", islet, new Vector3(0f, 2.55f, 0f), new Vector3(1.85f, 1.15f, 1.55f), towerWallMat, false);
            CreateBox("TowerArchFront2", islet, new Vector3(0f, 2.45f, 0.79f), new Vector3(0.48f, 0.72f, 0.06f), darkArchMat, false);
            CreateBox("TowerEave2", islet, new Vector3(0f, 3.18f, 0f), new Vector3(2.25f, 0.16f, 1.95f), tileRoofMat, false);

            // Tier 3 + Spire
            CreateBox("TowerTier3", islet, new Vector3(0f, 3.66f, 0f), new Vector3(1.25f, 0.80f, 1.05f), towerWallMat, false);
            CreateBox("TowerRoofCap", islet, new Vector3(0f, 4.18f, 0f), new Vector3(1.60f, 0.24f, 1.40f), tileRoofMat, false);
            CreateSphere("TowerGoldFinial", islet, new Vector3(0f, 4.46f, 0f), Vector3.one * 0.32f, goldMat);

            // --- SCARLET ARCH BRIDGE (Cau The Huc style) ---
            Transform bridge = CreateGroup("ScarletArchBridge", group);
            int plankCount = 7;
            float startX = 9.4f;
            float endX = 4.2f;
            float zBridge = -3.0f;

            for (int i = 0; i < plankCount; i++)
            {
                float t = i / (float)(plankCount - 1);
                float x = Mathf.Lerp(startX, endX, t);
                float archY = 0.16f + Mathf.Sin(t * Mathf.PI) * 0.45f + t * 0.16f;
                float stepWidth = (startX - endX) / (plankCount - 1) + 0.15f;

                CreateBox($"BridgeDeck_{i}", bridge, new Vector3(x, archY, zBridge), new Vector3(stepWidth, 0.16f, 2.25f), deckWoodMat, true);
                CreateBox($"BridgePostN_{i}", bridge, new Vector3(x, archY + 0.55f, zBridge + 1.05f), new Vector3(0.14f, 1.0f, 0.14f), scarletMat, false);
                CreateBox($"BridgePostS_{i}", bridge, new Vector3(x, archY + 0.55f, zBridge - 1.05f), new Vector3(0.14f, 1.0f, 0.14f), scarletMat, false);
                CreateBox($"BridgeRailN_{i}", bridge, new Vector3(x, archY + 0.96f, zBridge + 1.05f), new Vector3(stepWidth, 0.10f, 0.12f), scarletMat, true);
                CreateBox($"BridgeRailS_{i}", bridge, new Vector3(x, archY + 0.96f, zBridge - 1.05f), new Vector3(stepWidth, 0.10f, 0.12f), scarletMat, true);
            }

            // --- JADE LAKE TEMPLE PAVILION AT END OF SCARLET BRIDGE ---
            Transform pav = CreateGroup("JadeLakePavilion", group);
            pav.localPosition = new Vector3(2.3f, 0.34f, -3.0f);
            CreateBox("PavilionDeck", pav, new Vector3(0f, 0f, 0f), new Vector3(3.8f, 0.24f, 3.8f), stoneMat, true);
            CreateBox("PavilionTrim", pav, new Vector3(0f, 0.14f, 0f), new Vector3(3.4f, 0.08f, 3.4f), scarletMat, false);

            Vector3[] pillarOffsets =
            {
                new Vector3(-1.45f, 1.45f, -1.45f),
                new Vector3(1.45f, 1.45f, -1.45f),
                new Vector3(-1.45f, 1.45f, 1.45f),
                new Vector3(1.45f, 1.45f, 1.45f)
            };
            for (int i = 0; i < pillarOffsets.Length; i++)
            {
                CreateCylinder($"PavilionPillar_{i}", pav, pillarOffsets[i], new Vector3(0.24f, 1.35f, 0.24f), scarletMat, true);
            }

            CreateBox("PavilionRoof1", pav, new Vector3(0f, 2.95f, 0f), new Vector3(4.5f, 0.24f, 4.5f), tileRoofMat, false);
            CreateBox("PavilionRoof2", pav, new Vector3(0f, 3.38f, 0f), new Vector3(3.0f, 0.36f, 3.0f), tileRoofMat, false);
            CreateBox("PavilionRoofRidge", pav, new Vector3(0f, 3.68f, 0f), new Vector3(1.4f, 0.24f, 1.4f), goldMat, false);
            AddHangingLantern(pav, new Vector3(0f, 2.52f, 0f), new Color(1.0f, 0.32f, 0.20f), true);
        }

        private void BuildOldQuarterTubeHouses()
        {
            Transform group = CreateGroup("OldQuarter_TubeHouses");

            // West row facing East (yaw = 90)
            BuildTubeHouse(group, "TubeHouse_West_1", new Vector3(-28.8f, 0f, -16.5f), 90f, 6.2f, 8.2f, 6.2f,
                new Color(0.95f, 0.78f, 0.35f), new Color(0.84f, 0.24f, 0.22f), "PHO HANOI");
            BuildTubeHouse(group, "TubeHouse_West_2", new Vector3(-28.8f, 0f, -9.8f), 90f, 5.8f, 10.4f, 6.0f,
                new Color(0.95f, 0.90f, 0.78f), new Color(0.18f, 0.62f, 0.58f), "BANH MI");
            BuildTubeHouse(group, "TubeHouse_West_CafeBack", new Vector3(-28.8f, 0f, -2.0f), 90f, 7.0f, 9.2f, 6.2f,
                new Color(0.94f, 0.74f, 0.36f), new Color(0.76f, 0.28f, 0.18f), "CA PHE HANOI");
            BuildTubeHouse(group, "TubeHouse_West_4", new Vector3(-28.8f, 0f, 6.2f), 90f, 6.0f, 11.2f, 6.0f,
                new Color(0.70f, 0.88f, 0.82f), new Color(0.88f, 0.42f, 0.36f), "AO DAI");
            BuildTubeHouse(group, "TubeHouse_West_5", new Vector3(-28.8f, 0f, 13.5f), 90f, 6.2f, 8.6f, 6.0f,
                new Color(0.96f, 0.66f, 0.56f), new Color(0.24f, 0.48f, 0.72f), "SILK SHOP");

            // North Lantern Street row facing South (yaw = 180)
            BuildTubeHouse(group, "TubeHouse_North_1", new Vector3(-20.0f, 0f, 28.8f), 180f, 6.4f, 9.4f, 6.2f,
                new Color(0.96f, 0.82f, 0.44f), new Color(0.84f, 0.25f, 0.22f), "TEA HOUSE");
            BuildTubeHouse(group, "TubeHouse_North_2", new Vector3(-12.2f, 0f, 28.8f), 180f, 6.0f, 11.0f, 6.0f,
                new Color(0.80f, 0.89f, 0.96f), new Color(0.92f, 0.55f, 0.20f), "MUSIC SHOP");
            BuildTubeHouse(group, "TubeHouse_North_3", new Vector3(-4.2f, 0f, 28.8f), 180f, 6.8f, 8.8f, 6.2f,
                new Color(0.95f, 0.72f, 0.42f), new Color(0.85f, 0.20f, 0.18f), "LANTERNS");
            BuildTubeHouse(group, "TubeHouse_North_4", new Vector3(4.0f, 0f, 28.8f), 180f, 6.2f, 10.6f, 6.0f,
                new Color(0.96f, 0.91f, 0.82f), new Color(0.22f, 0.65f, 0.56f), "BAKERY");
            BuildTubeHouse(group, "TubeHouse_North_5", new Vector3(12.0f, 0f, 28.8f), 180f, 6.0f, 9.0f, 6.0f,
                new Color(0.94f, 0.64f, 0.68f), new Color(0.32f, 0.46f, 0.78f), "FASHION");
            BuildTubeHouse(group, "TubeHouse_North_6", new Vector3(20.0f, 0f, 28.8f), 180f, 6.4f, 10.2f, 6.0f,
                new Color(0.76f, 0.90f, 0.72f), new Color(0.86f, 0.34f, 0.24f), "SCOOTERS");

            // East-South & East-North accents facing West (yaw = -90)
            BuildTubeHouse(group, "TubeHouse_East_1", new Vector3(28.8f, 0f, -14.5f), -90f, 6.4f, 9.6f, 6.0f,
                new Color(0.95f, 0.84f, 0.48f), new Color(0.20f, 0.58f, 0.74f), "PHOTO STUDIO");
            BuildTubeHouse(group, "TubeHouse_East_2", new Vector3(28.8f, 0f, -7.2f), -90f, 6.0f, 8.2f, 6.0f,
                new Color(0.96f, 0.88f, 0.78f), new Color(0.84f, 0.26f, 0.24f), "SOUVENIRS");
            BuildTubeHouse(group, "TubeHouse_East_3", new Vector3(28.8f, 0f, 16.5f), -90f, 6.4f, 10.4f, 6.0f,
                new Color(0.78f, 0.86f, 0.96f), new Color(0.90f, 0.48f, 0.22f), "PET CAFE");

            // South scenic backdrop houses facing North (yaw = 0)
            BuildTubeHouse(group, "TubeHouse_South_1", new Vector3(-20.0f, 0f, -29.0f), 0f, 6.5f, 8.8f, 6.0f,
                new Color(0.96f, 0.78f, 0.42f), new Color(0.24f, 0.62f, 0.54f), "MINI MART");
            BuildTubeHouse(group, "TubeHouse_South_2", new Vector3(12.5f, 0f, -29.0f), 0f, 6.5f, 9.8f, 6.0f,
                new Color(0.95f, 0.70f, 0.58f), new Color(0.32f, 0.50f, 0.80f), "HOME DECOR");
            BuildTubeHouse(group, "TubeHouse_South_3", new Vector3(20.5f, 0f, -29.0f), 0f, 6.2f, 8.4f, 6.0f,
                new Color(0.82f, 0.92f, 0.80f), new Color(0.86f, 0.28f, 0.22f), "ICE CREAM");
        }

        private void BuildTubeHouse(
            Transform parent,
            string houseName,
            Vector3 position,
            float yaw,
            float width,
            float height,
            float depth,
            Color wallColor,
            Color awningColor,
            string shopSign)
        {
            GameObject houseGo = new GameObject(houseName);
            houseGo.transform.SetParent(parent, false);
            houseGo.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            Transform t = houseGo.transform;

            Material wallMat = StylizedMaterialFactory.GetColor(wallColor, 0.16f);
            Material trimMat = StylizedMaterialFactory.GetColor(new Color(0.97f, 0.95f, 0.90f), 0.2f);
            Material roofMat = StylizedMaterialFactory.GetColor(new Color(0.76f, 0.29f, 0.20f), 0.24f);
            Material shutterMat = StylizedMaterialFactory.GetColor(new Color(0.16f, 0.46f, 0.36f), 0.25f);
            Material glassMat = StylizedMaterialFactory.GetColor(new Color(0.55f, 0.80f, 0.95f), 0.68f, preferLit: true);
            Material awningMat = StylizedMaterialFactory.GetColor(awningColor, 0.22f);
            Material woodMat = StylizedMaterialFactory.GetColor(new Color(0.45f, 0.28f, 0.16f), 0.22f);

            // Main facade block with collider
            CreateBox("MainBody", t, new Vector3(0f, height * 0.5f, 0f), new Vector3(width, height, depth), wallMat, true);

            // White cornice bands
            CreateBox("GroundTrim", t, new Vector3(0f, 3.2f, depth * 0.5f + 0.06f), new Vector3(width + 0.18f, 0.22f, 0.22f), trimMat, false);
            CreateBox("RoofTrim", t, new Vector3(0f, height - 0.1f, 0f), new Vector3(width + 0.3f, 0.28f, depth + 0.3f), trimMat, false);

            // Pitched Vietnamese terracotta roof
            CreateBox("RoofLower", t, new Vector3(0f, height + 0.45f, 0f), new Vector3(width + 0.6f, 0.65f, depth + 0.6f), roofMat, false);
            CreateBox("RoofUpper", t, new Vector3(0f, height + 1.05f, 0f), new Vector3(width * 0.72f, 0.65f, depth * 0.68f), roofMat, false);

            // Ground-floor shop doorway + glowing window + striped awning
            CreateBox("ShopDoor", t, new Vector3(-width * 0.2f, 1.35f, depth * 0.5f + 0.03f), new Vector3(1.35f, 2.5f, 0.10f), woodMat, false);
            CreateBox("ShopWindow", t, new Vector3(width * 0.22f, 1.55f, depth * 0.5f + 0.03f), new Vector3(1.9f, 1.65f, 0.10f), glassMat, false);

            GameObject awning = CreateBox("ShopAwning", t, new Vector3(0f, 2.85f, depth * 0.5f + 0.72f), new Vector3(width - 0.3f, 0.18f, 1.5f), awningMat, false);
            awning.transform.localEulerAngles = new Vector3(18f, 0f, 0f);

            // Cute shop sign board
            CreateBox("SignBoard", t, new Vector3(0f, 3.65f, depth * 0.5f + 0.14f), new Vector3(width * 0.72f, 0.72f, 0.14f), awningMat, false);
            CreateWorldSignText(t, shopSign, new Vector3(0f, 3.65f, depth * 0.5f + 0.24f), Vector3.zero, 0.042f, Color.white);

            // Upper floor balcony + louvered shutters
            if (height >= 7.5f)
            {
                CreateBox("BalconySlab", t, new Vector3(0f, 4.5f, depth * 0.5f + 0.55f), new Vector3(width * 0.74f, 0.18f, 1.1f), trimMat, false);
                CreateBox("BalconyRail", t, new Vector3(0f, 5.05f, depth * 0.5f + 1.04f), new Vector3(width * 0.74f, 0.72f, 0.10f), woodMat, false);

                CreateBox("UpperWinL", t, new Vector3(-width * 0.2f, 5.85f, depth * 0.5f + 0.04f), new Vector3(1.1f, 1.55f, 0.10f), glassMat, false);
                CreateBox("ShutterL", t, new Vector3(-width * 0.2f - 0.7f, 5.85f, depth * 0.5f + 0.06f), new Vector3(0.32f, 1.55f, 0.08f), shutterMat, false);
                CreateBox("UpperWinR", t, new Vector3(width * 0.2f, 5.85f, depth * 0.5f + 0.04f), new Vector3(1.1f, 1.55f, 0.10f), glassMat, false);
                CreateBox("ShutterR", t, new Vector3(width * 0.2f + 0.7f, 5.85f, depth * 0.5f + 0.06f), new Vector3(0.32f, 1.55f, 0.08f), shutterMat, false);
            }
        }

        private void BuildSidewalkCafeCorner()
        {
            Transform group = CreateGroup("SidewalkCafe_Corner");
            group.localPosition = new Vector3(-22.8f, 0f, -2.0f);

            Material tableMat = StylizedMaterialFactory.GetColor(new Color(0.95f, 0.94f, 0.90f), 0.35f);
            Material blueStoolMat = StylizedMaterialFactory.GetColor(new Color(0.22f, 0.56f, 0.92f), 0.32f);
            Material redStoolMat = StylizedMaterialFactory.GetColor(new Color(0.90f, 0.30f, 0.30f), 0.32f);
            Material poleMat = StylizedMaterialFactory.GetColor(new Color(0.36f, 0.38f, 0.42f), 0.45f);
            Material umbrellaMat1 = StylizedMaterialFactory.GetColor(new Color(0.94f, 0.36f, 0.26f), 0.2f);
            Material umbrellaMat2 = StylizedMaterialFactory.GetColor(new Color(0.18f, 0.68f, 0.62f), 0.2f);
            Material cupMat = StylizedMaterialFactory.GetColor(new Color(0.98f, 0.98f, 0.98f), 0.45f);

            Vector3[] tableSpots =
            {
                new Vector3(0.0f, 0f, -3.2f),
                new Vector3(0.5f, 0f, 0.0f),
                new Vector3(0.0f, 0f, 3.2f)
            };

            for (int i = 0; i < tableSpots.Length; i++)
            {
                Transform set = CreateGroup($"CafeSet_{i}", group);
                set.localPosition = tableSpots[i];

                // Low Vietnamese sidewalk table
                CreateBox("TableTop", set, new Vector3(0f, 0.56f, 0f), new Vector3(0.85f, 0.08f, 0.85f), tableMat, true);
                CreateCylinder("TableLeg", set, new Vector3(0f, 0.28f, 0f), new Vector3(0.12f, 0.28f, 0.12f), poleMat, false);

                // Tiny iced coffee cups
                CreateCylinder("Cup1", set, new Vector3(-0.18f, 0.68f, 0.12f), new Vector3(0.11f, 0.09f, 0.11f), cupMat, false);
                CreateCylinder("Cup2", set, new Vector3(0.16f, 0.68f, -0.10f), new Vector3(0.11f, 0.09f, 0.11f), cupMat, false);

                // Tiny iconic plastic stools
                Material stoolMat = (i % 2 == 0) ? blueStoolMat : redStoolMat;
                CreateBox("Stool1", set, new Vector3(-0.72f, 0.22f, 0.25f), new Vector3(0.36f, 0.42f, 0.36f), stoolMat, true);
                CreateBox("Stool2", set, new Vector3(0.72f, 0.22f, -0.25f), new Vector3(0.36f, 0.42f, 0.36f), stoolMat, true);

                // Patio umbrella
                CreateCylinder("UmbrellaPole", set, new Vector3(0f, 1.45f, 0f), new Vector3(0.08f, 1.35f, 0.08f), poleMat, false);
                CreateCylinder("UmbrellaCanopy", set, new Vector3(0f, 2.65f, 0f), new Vector3(2.45f, 0.14f, 2.45f), i % 2 == 0 ? umbrellaMat1 : umbrellaMat2, false);
            }
        }

        private void BuildLakesideMusicPavilion()
        {
            Transform group = CreateGroup("Lakeside_Music_Pavilion");
            group.localPosition = new Vector3(23.2f, 0f, 5.5f);

            Material stageDeckMat = StylizedMaterialFactory.GetColor(new Color(0.18f, 0.24f, 0.38f), 0.32f);
            Material stageTrimMat = StylizedMaterialFactory.GetColor(new Color(0.32f, 0.74f, 0.98f), 0.40f);
            Material goldMat = StylizedMaterialFactory.GetColor(new Color(1.0f, 0.80f, 0.26f), 0.50f);
            Material speakerMat = StylizedMaterialFactory.GetColor(new Color(0.14f, 0.15f, 0.20f), 0.35f);
            Material neonMat = StylizedMaterialFactory.GetEmissive(new Color(0.35f, 0.84f, 1.0f), new Color(0.35f, 0.84f, 1.0f), 1.8f);

            // Walkable stage cylinder + wide entrance steps facing West (toward Hoan Kiem)
            CreateCylinder("StageDeck", group, new Vector3(0f, 0.22f, 0f), new Vector3(7.4f, 0.22f, 7.4f), stageDeckMat, true);
            CreateCylinder("StageNeonRing", group, new Vector3(0f, 0.45f, 0f), new Vector3(7.65f, 0.04f, 7.65f), neonMat, false);
            CreateBox("StageStep1", group, new Vector3(-3.8f, 0.14f, 0f), new Vector3(1.1f, 0.26f, 3.0f), stageTrimMat, true);
            CreateBox("StageStep2", group, new Vector3(-4.5f, 0.06f, 0f), new Vector3(0.9f, 0.12f, 3.2f), stageTrimMat, true);

            // Stylized stage arch frame behind Sky Star
            CreateBox("ArchPillarN", group, new Vector3(2.2f, 2.65f, 2.7f), new Vector3(0.42f, 4.4f, 0.42f), stageTrimMat, true);
            CreateBox("ArchPillarS", group, new Vector3(2.2f, 2.65f, -2.7f), new Vector3(0.42f, 4.4f, 0.42f), stageTrimMat, true);
            CreateBox("ArchHeader", group, new Vector3(2.2f, 4.75f, 0f), new Vector3(0.55f, 0.72f, 6.1f), stageDeckMat, false);
            CreateBox("ArchGoldBar", group, new Vector3(1.92f, 4.75f, 0f), new Vector3(0.12f, 0.18f, 5.5f), goldMat, false);
            CreateWorldSignText(group, "FAKEWORLD STAGE", new Vector3(1.82f, 4.76f, 0f), new Vector3(0f, 90f, 0f), 0.046f, Color.white);

            // Speaker stacks
            CreateBox("SpeakerN", group, new Vector3(1.4f, 1.35f, 2.4f), new Vector3(0.9f, 1.7f, 0.9f), speakerMat, true);
            CreateBox("SpeakerS", group, new Vector3(1.4f, 1.35f, -2.4f), new Vector3(0.9f, 1.7f, 0.9f), speakerMat, true);
            CreateSphere("SpeakerConeN", group, new Vector3(0.93f, 1.55f, 2.4f), new Vector3(0.16f, 0.45f, 0.45f), goldMat);
            CreateSphere("SpeakerConeS", group, new Vector3(0.93f, 1.55f, -2.4f), new Vector3(0.16f, 0.45f, 0.45f), goldMat);

            // Glowing stage spotlights
            AddHangingLantern(group, new Vector3(1.6f, 4.25f, -1.6f), new Color(0.35f, 0.85f, 1.0f), true);
            AddHangingLantern(group, new Vector3(1.6f, 4.25f, 0.0f), new Color(1.0f, 0.78f, 0.30f), false);
            AddHangingLantern(group, new Vector3(1.6f, 4.25f, 1.6f), new Color(1.0f, 0.42f, 0.72f), true);
        }

        private void BuildWelcomeArchGate()
        {
            Transform group = CreateGroup("FakeWorld_WelcomeArch");
            group.localPosition = new Vector3(-5.0f, 0f, -23.5f);

            Material scarletMat = StylizedMaterialFactory.GetColor(new Color(0.84f, 0.22f, 0.20f), 0.28f);
            Material goldMat = StylizedMaterialFactory.GetColor(new Color(0.98f, 0.78f, 0.26f), 0.42f);
            Material roofMat = StylizedMaterialFactory.GetColor(new Color(0.72f, 0.24f, 0.18f), 0.25f);

            CreateCylinder("GatePillarL", group, new Vector3(-3.4f, 2.2f, 0f), new Vector3(0.45f, 2.2f, 0.45f), scarletMat, true);
            CreateCylinder("GatePillarR", group, new Vector3(3.4f, 2.2f, 0f), new Vector3(0.45f, 2.2f, 0.45f), scarletMat, true);
            CreateBox("GateCrossBeam", group, new Vector3(0f, 4.35f, 0f), new Vector3(8.2f, 0.85f, 0.75f), scarletMat, false);
            CreateBox("GateRoof", group, new Vector3(0f, 4.98f, 0f), new Vector3(9.0f, 0.45f, 1.45f), roofMat, false);
            CreateBox("GatePlaque", group, new Vector3(0f, 4.35f, 0.42f), new Vector3(5.6f, 0.56f, 0.10f), goldMat, false);
            CreateWorldSignText(group, "FAKEWORLD - HANOI", new Vector3(0f, 4.35f, 0.52f), new Vector3(0f, 180f, 0f), 0.044f, new Color(0.28f, 0.08f, 0.06f));
        }

        private void BuildLanternGarlands()
        {
            Transform group = CreateGroup("Festival_Lantern_Garlands");

            // Overhead lantern garlands across North Lantern Street & West Cafe Avenue
            BuildLanternSpan(group, new Vector3(-11.5f, 0f, 22.5f), new Vector3(11.5f, 0f, 22.5f), 9);
            BuildLanternSpan(group, new Vector3(-13.5f, 0f, 13.8f), new Vector3(13.5f, 0f, 13.8f), 9);
            BuildLanternSpan(group, new Vector3(-20.5f, 0f, -8.0f), new Vector3(-20.5f, 0f, 4.5f), 6);
        }

        private void BuildLanternSpan(Transform parent, Vector3 start, Vector3 end, int lanternCount)
        {
            Material poleMat = StylizedMaterialFactory.GetColor(new Color(0.32f, 0.24f, 0.20f), 0.25f);
            Material cordMat = StylizedMaterialFactory.GetColor(new Color(0.18f, 0.16f, 0.16f), 0.2f);
            Color[] palette =
            {
                new Color(1.0f, 0.26f, 0.22f),
                new Color(1.0f, 0.72f, 0.18f),
                new Color(1.0f, 0.44f, 0.58f),
                new Color(0.24f, 0.82f, 0.76f)
            };

            CreateCylinder("GarlandPoleA", parent, start + Vector3.up * 2.65f, new Vector3(0.18f, 2.65f, 0.18f), poleMat, true);
            CreateCylinder("GarlandPoleB", parent, end + Vector3.up * 2.65f, new Vector3(0.18f, 2.65f, 0.18f), poleMat, true);

            Vector3 topA = start + Vector3.up * 5.05f;
            Vector3 topB = end + Vector3.up * 5.05f;
            Vector3 mid = (topA + topB) * 0.5f;
            float dist = Vector3.Distance(topA, topB);
            GameObject cord = CreateBox("GarlandCord", parent, mid, new Vector3(0.05f, 0.05f, dist), cordMat, false);
            cord.transform.LookAt(topB);

            for (int i = 1; i <= lanternCount; i++)
            {
                float t = i / (float)(lanternCount + 1);
                Vector3 pos = Vector3.Lerp(topA, topB, t);
                pos.y -= Mathf.Sin(t * Mathf.PI) * 0.65f;
                AddHangingLantern(parent, pos, palette[i % palette.Length], i == lanternCount / 2);
            }
        }

        private void BuildTreesBenchesAndLamps()
        {
            Transform group = CreateGroup("Trees_Benches_StreetLamps");

            // Lush Banyan trees around Hoan Kiem promenade
            BuildStylizedTree(group, new Vector3(-11.8f, 0f, -10.5f), false, 1.15f);
            BuildStylizedTree(group, new Vector3(-11.8f, 0f, 10.5f), false, 1.10f);
            BuildStylizedTree(group, new Vector3(11.8f, 0f, 10.8f), false, 1.18f);
            BuildStylizedTree(group, new Vector3(-12.2f, 0f, 0.5f), false, 1.05f);

            // Vibrant Vietnamese Red Flamboyant (Phuong Vi) blossom trees
            BuildStylizedTree(group, new Vector3(11.8f, 0f, -11.5f), true, 1.12f);
            BuildStylizedTree(group, new Vector3(22.0f, 0f, -20.5f), true, 1.08f);
            BuildStylizedTree(group, new Vector3(-22.5f, 0f, 20.5f), true, 1.06f);
            BuildStylizedTree(group, new Vector3(23.0f, 0f, 20.5f), true, 1.0f);
            BuildStylizedTree(group, new Vector3(-16.0f, 0f, -23.0f), true, 1.05f);
            BuildStylizedTree(group, new Vector3(6.5f, 0f, -23.0f), false, 1.05f);

            // Lakeside wooden park benches
            BuildParkBench(group, new Vector3(-3.5f, 0f, -10.2f), 0f);
            BuildParkBench(group, new Vector3(4.5f, 0f, -10.2f), 0f);
            BuildParkBench(group, new Vector3(-4.5f, 0f, 10.2f), 180f);
            BuildParkBench(group, new Vector3(4.5f, 0f, 10.2f), 180f);

            // Vintage glowing Hanoi street lamps
            Vector3[] lampSpots =
            {
                new Vector3(-13.2f, 0f, -13.2f),
                new Vector3(13.2f, 0f, -13.2f),
                new Vector3(-13.2f, 0f, 13.2f),
                new Vector3(13.2f, 0f, 13.2f),
                new Vector3(0.0f, 0f, -13.4f),
                new Vector3(0.0f, 0f, 13.4f)
            };
            for (int i = 0; i < lampSpots.Length; i++)
            {
                BuildStreetLamp(group, lampSpots[i], i < 4);
            }
        }

        private void BuildStylizedTree(Transform parent, Vector3 pos, bool isFlamboyantBlossom, float scale)
        {
            Transform tree = CreateGroup(isFlamboyantBlossom ? "FlamboyantTree" : "BanyanTree", parent);
            tree.localPosition = pos;
            tree.localScale = Vector3.one * scale;

            Material trunkMat = StylizedMaterialFactory.GetColor(new Color(0.45f, 0.30f, 0.20f), 0.15f);
            Material leafPrimary = isFlamboyantBlossom
                ? StylizedMaterialFactory.GetColor(new Color(0.94f, 0.34f, 0.24f), 0.18f)
                : StylizedMaterialFactory.GetColor(new Color(0.24f, 0.66f, 0.34f), 0.16f);
            Material leafSecondary = isFlamboyantBlossom
                ? StylizedMaterialFactory.GetColor(new Color(0.98f, 0.54f, 0.22f), 0.20f)
                : StylizedMaterialFactory.GetColor(new Color(0.38f, 0.78f, 0.38f), 0.18f);

            CreateCylinder("Trunk", tree, new Vector3(0f, 1.45f, 0f), new Vector3(0.46f, 1.45f, 0.46f), trunkMat, true);
            CreateSphere("CanopyMain", tree, new Vector3(0f, 3.45f, 0f), new Vector3(2.8f, 2.1f, 2.8f), leafPrimary);
            CreateSphere("CanopySide1", tree, new Vector3(-1.1f, 3.05f, 0.65f), new Vector3(1.8f, 1.5f, 1.8f), leafSecondary);
            CreateSphere("CanopySide2", tree, new Vector3(1.1f, 3.10f, -0.55f), new Vector3(1.9f, 1.55f, 1.9f), leafSecondary);
            CreateSphere("CanopyTop", tree, new Vector3(0.2f, 4.35f, 0.15f), new Vector3(1.65f, 1.25f, 1.65f), leafSecondary);
        }

        private void BuildParkBench(Transform parent, Vector3 pos, float yaw)
        {
            Transform bench = CreateGroup("ParkBench", parent);
            bench.SetPositionAndRotation(pos, Quaternion.Euler(0f, yaw, 0f));

            Material woodMat = StylizedMaterialFactory.GetColor(new Color(0.64f, 0.38f, 0.22f), 0.25f);
            Material ironMat = StylizedMaterialFactory.GetColor(new Color(0.20f, 0.22f, 0.26f), 0.45f);

            CreateBox("Seat", bench, new Vector3(0f, 0.48f, 0f), new Vector3(2.1f, 0.12f, 0.62f), woodMat, true);
            CreateBox("Backrest", bench, new Vector3(0f, 0.88f, -0.26f), new Vector3(2.1f, 0.48f, 0.10f), woodMat, true);
            CreateBox("LegL", bench, new Vector3(-0.85f, 0.24f, 0f), new Vector3(0.14f, 0.48f, 0.56f), ironMat, false);
            CreateBox("LegR", bench, new Vector3(0.85f, 0.24f, 0f), new Vector3(0.14f, 0.48f, 0.56f), ironMat, false);
        }

        private void BuildStreetLamp(Transform parent, Vector3 pos, bool includePointLight)
        {
            Transform lamp = CreateGroup("VintageStreetLamp", parent);
            lamp.localPosition = pos;

            Material ironMat = StylizedMaterialFactory.GetColor(new Color(0.16f, 0.20f, 0.24f), 0.45f);
            Color warmGlow = new Color(1.0f, 0.80f, 0.42f);
            Material bulbMat = StylizedMaterialFactory.CreateDynamicEmissiveInstance(new Color(1.0f, 0.94f, 0.78f), warmGlow);

            CreateCylinder("Post", lamp, new Vector3(0f, 2.0f, 0f), new Vector3(0.14f, 2.0f, 0.14f), ironMat, true);
            CreateBox("BasePlinth", lamp, new Vector3(0f, 0.25f, 0f), new Vector3(0.45f, 0.5f, 0.45f), ironMat, false);
            CreateSphere("LampGlobe", lamp, new Vector3(0f, 4.18f, 0f), Vector3.one * 0.46f, bulbMat);
            CreateCylinder("LampCap", lamp, new Vector3(0f, 4.46f, 0f), new Vector3(0.56f, 0.08f, 0.56f), ironMat, false);

            if (_dayNight != null)
            {
                _dayNight.RegisterNightEmissive(bulbMat, warmGlow);
            }

            if (includePointLight)
            {
                GameObject lightGo = new GameObject("LampLight");
                lightGo.transform.SetParent(lamp, false);
                lightGo.transform.localPosition = new Vector3(0f, 4.0f, 0f);
                Light pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = warmGlow;
                pt.range = 13f;
                pt.intensity = 0.6f;
                if (_dayNight != null)
                {
                    _dayNight.RegisterNightLight(pt);
                }
            }
        }

        private void BuildCollectibleLanterns()
        {
            Transform group = CreateGroup("Collectible_Festival_Lanterns");

            (Vector3 pos, string label)[] pedestals =
            {
                (new Vector3(-14.2f, 0f, -6.5f), "Cafe Corner Lantern"),
                (new Vector3(0.0f, 0f, 11.4f), "Hoan Kiem North Lantern"),
                (new Vector3(13.8f, 0f, 12.2f), "Lantern Square Beacon")
            };

            Material stoneMat = StylizedMaterialFactory.GetColor(new Color(0.78f, 0.74f, 0.68f), 0.22f);
            Material goldMat = StylizedMaterialFactory.GetColor(new Color(0.95f, 0.74f, 0.24f), 0.40f);

            for (int i = 0; i < pedestals.Length; i++)
            {
                GameObject go = new GameObject($"CollectibleLantern_{i + 1}");
                go.transform.SetParent(group, false);
                go.transform.localPosition = pedestals[i].pos;

                LanternPositions.Add(pedestals[i].pos);

                CreateCylinder("PedestalBase", go.transform, new Vector3(0f, 0.42f, 0f), new Vector3(0.58f, 0.42f, 0.58f), stoneMat, true);
                CreateCylinder("PedestalTrim", go.transform, new Vector3(0f, 0.86f, 0f), new Vector3(0.66f, 0.05f, 0.66f), goldMat, false);

                GameObject orb = CreateSphere("LanternOrb", go.transform, new Vector3(0f, 1.48f, 0f), new Vector3(0.46f, 0.56f, 0.46f), stoneMat);
                CreateCylinder("OrbCapTop", orb.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.45f, 0.08f, 0.45f), goldMat, false);
                CreateCylinder("OrbCapBot", orb.transform, new Vector3(0f, -0.55f, 0f), new Vector3(0.45f, 0.08f, 0.45f), goldMat, false);

                GameObject lightGo = new GameObject("LanternGlow");
                lightGo.transform.SetParent(go.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                Light pt = lightGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.68f, 0.25f);
                pt.range = 8f;
                pt.enabled = false;

                SphereCollider interactCol = go.AddComponent<SphereCollider>();
                interactCol.isTrigger = true;
                interactCol.center = new Vector3(0f, 1.1f, 0f);
                interactCol.radius = 1.6f;

                CollectibleLantern collectible = go.AddComponent<CollectibleLantern>();
                collectible.Initialize("festival_lantern", pedestals[i].label, orb.transform, orb.GetComponent<Renderer>(), pt);
            }
        }

        private void BuildLandmarkTriggers()
        {
            Transform group = CreateGroup("Landmark_Triggers");

            CreateLandmark(group, "landmark_scarlet_bridge", "Scarlet Arch Bridge & Jade Pavilion", new Vector3(2.3f, 1.2f, -3.0f), new Vector3(4.5f, 3.0f, 4.5f));
            CreateLandmark(group, "landmark_sidewalk_cafe", "Old Quarter Sidewalk Cafe", new Vector3(-22.0f, 1.2f, -2.0f), new Vector3(6.5f, 3.0f, 8.5f));
            CreateLandmark(group, "landmark_music_pavilion", "Lakeside Music Pavilion", new Vector3(22.5f, 1.5f, 5.5f), new Vector3(8.5f, 4.0f, 8.5f));
            CreateLandmark(group, "landmark_lantern_street", "Old Quarter Lantern Street", new Vector3(0.0f, 1.2f, 22.0f), new Vector3(14.0f, 3.0f, 5.5f));
        }

        private void BuildSpawnMarkers()
        {
            Transform group = CreateGroup("SpawnPoints");
            CreateSpawnMarker(group, "Spawn_Solo_And_Host", MultiplayerSpawnPoints[0]);
            CreateSpawnMarker(group, "Spawn_Multiplayer_Player2", MultiplayerSpawnPoints[1]);
        }

        private void AddHangingLantern(Transform parent, Vector3 localPos, Color lanternColor, bool addSoftLight)
        {
            Material lanternMat = StylizedMaterialFactory.CreateDynamicEmissiveInstance(lanternColor, lanternColor);
            CreateSphere("HangingLantern", parent, localPos, new Vector3(0.36f, 0.46f, 0.36f), lanternMat);

            if (_dayNight != null)
            {
                _dayNight.RegisterNightEmissive(lanternMat, lanternColor);
            }

            if (addSoftLight)
            {
                GameObject lgo = new GameObject("LanternSoftLight");
                lgo.transform.SetParent(parent, false);
                lgo.transform.localPosition = localPos;
                Light pt = lgo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = lanternColor;
                pt.range = 7.5f;
                pt.intensity = 0.5f;
                if (_dayNight != null)
                {
                    _dayNight.RegisterNightLight(pt);
                }
            }
        }

        private static void BuildCrosswalk(Transform parent, Vector3 center, bool alongZ, Material mat)
        {
            for (int i = -2; i <= 2; i++)
            {
                Vector3 offset = alongZ ? new Vector3(i * 0.9f, 0f, 0f) : new Vector3(0f, 0f, i * 0.9f);
                Vector3 scale = alongZ ? new Vector3(0.45f, 0.012f, 4.2f) : new Vector3(4.2f, 0.012f, 0.45f);
                CreateBox($"Crosswalk_{i}", parent, center + offset, scale, mat, false);
            }
        }

        private static void CreateLandmark(Transform parent, string id, string displayName, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject($"Landmark_{id}");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            LandmarkTrigger trigger = go.AddComponent<LandmarkTrigger>();
            trigger.Initialize(id, displayName, size);
        }

        private static void CreateSpawnMarker(Transform parent, string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
        }

        private static void CreateWorldSignText(Transform parent, string text, Vector3 localPos, Vector3 localEuler, float scale, Color color)
        {
            GameObject go = new GameObject("SignText");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = Vector3.one * scale;

            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.fontSize = 54;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontStyle = FontStyle.Bold;
            tm.color = color;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null && font.material != null)
                {
                    mr.sharedMaterial = font.material;
                }
            }
        }

        private static void CreateInvisibleBlocker(Transform parent, string name, Vector3 pos, Vector3 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            BoxCollider col = go.AddComponent<BoxCollider>();
            col.size = size;
        }

        private Transform CreateGroup(string name, Transform customParent = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(customParent != null ? customParent : _worldRoot, false);
            return go.transform;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            ConfigurePrimitive(go, mat, keepCollider);
            return go;
        }

        private static GameObject CreateCylinder(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            ConfigurePrimitive(go, mat, keepCollider);
            return go;
        }

        private static GameObject CreateSphere(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            ConfigurePrimitive(go, mat, false);
            return go;
        }

        private static void ConfigurePrimitive(GameObject go, Material mat, bool keepCollider)
        {
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null)
            {
                r.sharedMaterial = mat;
            }

            if (!keepCollider)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                {
                    SafeDestroy(col);
                }
            }
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(obj);
            }
            else
            {
                DestroyImmediate(obj);
            }
        }
    }
}
