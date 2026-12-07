namespace FakeWorld.Core
{
    /// <summary>
    /// Project-wide immutable constants for FAKEWORLD - YOUR SECOND WORLD.
    /// </summary>
    public static class GameConstants
    {
        public const string GameName = "FAKEWORLD";
        public const string GameSlogan = "YOUR SECOND WORLD";
        public const string PrototypeVersion = "0.1.0 (Phase 1 + 2P Multiplayer Prototype)";

        public const string MainMenuSceneName = "MainMenu";
        public const string HanoiSceneName = "HanoiOldQuarter";

        public const string CitiesConfigFile = "cities";
        public const string NpcsConfigFile = "npcs";
        public const string QuestsConfigFile = "quests";
        public const string NpcOverrideFileName = "npcs_override.json";
        public const string PlayerSaveFileName = "fakeworld_profile.json";

        public const string DefaultCityId = "hanoi";
        public const string DefaultServerAddress = "127.0.0.1";
        public const ushort DefaultServerPort = 7777;
        public const int MaxPrototypePlayers = 2;
        public const string DefaultBackendApiUrl = "http://localhost:5080";

        public const string TagNpc = "NPC";
        public const string TagInteractable = "Interactable";
        public const string TagLandmark = "Landmark";
        public const string TagCollectible = "Collectible";
    }
}
