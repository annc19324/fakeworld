using UnityEngine;

namespace FakeWorld.Core
{
    /// <summary>
    /// Determines how the playable city scene initializes player spawning and networking.
    /// </summary>
    public enum SessionLaunchMode
    {
        Solo = 0,
        HostLan = 1,
        ClientLan = 2,
        HostRelay = 3,
        ClientRelay = 4
    }

    /// <summary>
    /// Cross-scene runtime configuration and persisted user settings for PC and Android.
    /// </summary>
    public static class GameSessionConfig
    {
        private const string PrefPlayerName = "FW_PlayerName";
        private const string PrefOutfitColor = "FW_OutfitColor";
        private const string PrefMouseSens = "FW_MouseSensitivity";
        private const string PrefDaySpeed = "FW_DayNightSpeed";
        private const string PrefTouchUi = "FW_ForceTouchUi";
        private const string PrefHighShadows = "FW_HighShadows";
        private const string PrefMasterVol = "FW_MasterVolume";
        private const string PrefApiUrl = "FW_BackendApiUrl";
        private const string PrefBackendSync = "FW_EnableBackendSync";

        public static SessionLaunchMode LaunchMode { get; set; } = SessionLaunchMode.Solo;
        public static string SelectedCityId { get; set; } = GameConstants.DefaultCityId;
        public static string ServerAddress { get; set; } = GameConstants.DefaultServerAddress;
        public static ushort ServerPort { get; set; } = GameConstants.DefaultServerPort;
        public static string RelayJoinCode { get; set; } = string.Empty;

        public static string PlayerDisplayName
        {
            get => PlayerPrefs.GetString(PrefPlayerName, "Explorer");
            set
            {
                string sanitized = string.IsNullOrWhiteSpace(value) ? "Explorer" : value.Trim();
                if (sanitized.Length > 20)
                {
                    sanitized = sanitized.Substring(0, 20);
                }

                PlayerPrefs.SetString(PrefPlayerName, sanitized);
                PlayerPrefs.Save();
            }
        }

        public static Color PlayerOutfitColor
        {
            get
            {
                string hex = PlayerPrefs.GetString(PrefOutfitColor, "#38B6FF");
                return ColorUtility.TryParseHtmlString(hex, out Color parsed) ? parsed : new Color(0.22f, 0.71f, 1.0f);
            }
            set
            {
                PlayerPrefs.SetString(PrefOutfitColor, "#" + ColorUtility.ToHtmlStringRGB(value));
                PlayerPrefs.Save();
            }
        }

        public static float MouseSensitivity
        {
            get => PlayerPrefs.GetFloat(PrefMouseSens, 1.0f);
            set
            {
                PlayerPrefs.SetFloat(PrefMouseSens, Mathf.Clamp(value, 0.25f, 3.0f));
                PlayerPrefs.Save();
            }
        }

        public static float DayNightSpeedMultiplier
        {
            get => PlayerPrefs.GetFloat(PrefDaySpeed, 1.0f);
            set
            {
                PlayerPrefs.SetFloat(PrefDaySpeed, Mathf.Clamp(value, 0.0f, 12.0f));
                PlayerPrefs.Save();
            }
        }

        public static bool ForceTouchControls
        {
            get => PlayerPrefs.GetInt(PrefTouchUi, Application.isMobilePlatform ? 1 : 0) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefTouchUi, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool HighQualityShadows
        {
            get => PlayerPrefs.GetInt(PrefHighShadows, Application.isMobilePlatform ? 0 : 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefHighShadows, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(PrefMasterVol, 0.8f);
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(PrefMasterVol, clamped);
                PlayerPrefs.Save();
                AudioListener.volume = clamped;
            }
        }

        public static string BackendApiBaseUrl
        {
            get => PlayerPrefs.GetString(PrefApiUrl, GameConstants.DefaultBackendApiUrl);
            set
            {
                string clean = string.IsNullOrWhiteSpace(value)
                    ? GameConstants.DefaultBackendApiUrl
                    : value.Trim().TrimEnd('/');
                PlayerPrefs.SetString(PrefApiUrl, clean);
                PlayerPrefs.Save();
            }
        }

        public static bool EnableBackendSync
        {
            get => PlayerPrefs.GetInt(PrefBackendSync, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(PrefBackendSync, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool IsMultiplayerMode => LaunchMode != SessionLaunchMode.Solo;
    }
}
