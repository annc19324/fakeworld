using System.Collections.Generic;
using FakeWorld.Core;
using UnityEngine;

namespace FakeWorld.World
{
    /// <summary>
    /// Drives a smooth dynamic Day/Night cycle with stylized cartoon lighting,
    /// atmospheric sky/fog color ramps, shadow quality toggle, and automatic night lantern glow.
    /// </summary>
    public sealed class DayNightCycleController : MonoBehaviour
    {
        public static DayNightCycleController Instance { get; private set; }

        [Header("Cycle Settings")]
        [Range(0f, 24f)]
        [SerializeField] private float currentHour = 10.5f;
        [SerializeField] private float hoursPerRealMinute = 0.75f;

        public float CurrentHour => currentHour;
        public bool IsNightTime => currentHour < 6.2f || currentHour >= 18.2f;

        private Light _sunLight;
        private readonly List<Light> _nightPointLights = new List<Light>();
        private readonly List<Material> _nightEmissiveMaterials = new List<Material>();
        private readonly List<Color> _nightEmissiveBaseColors = new List<Color>();

        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        public void Initialize(Light sunLight)
        {
            _sunLight = sunLight;
            ApplyShadowSetting();
            UpdateLightingImmediate();
        }

        public void RegisterNightLight(Light pointLight)
        {
            if (pointLight != null && !_nightPointLights.Contains(pointLight))
            {
                _nightPointLights.Add(pointLight);
            }
        }

        public void ScanAndRegisterSceneNightLights(Transform worldRoot)
        {
            if (worldRoot == null)
            {
                return;
            }

            Light[] lights = worldRoot.GetComponentsInChildren<Light>(true);
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l != null && l.type == LightType.Point && l.GetComponentInParent<CollectibleLantern>() == null)
                {
                    RegisterNightLight(l);
                }
            }
        }

        public void RegisterNightEmissive(Material mat, Color glowColor)
        {
            if (mat != null)
            {
                _nightEmissiveMaterials.Add(mat);
                _nightEmissiveBaseColors.Add(glowColor);
            }
        }

        public void SetHour(float hour)
        {
            currentHour = Mathf.Repeat(hour, 24f);
            UpdateLightingImmediate();
        }

        public void ApplyShadowSetting()
        {
            if (_sunLight == null)
            {
                return;
            }

            _sunLight.shadows = GameSessionConfig.HighQualityShadows
                ? LightShadows.Soft
                : LightShadows.Hard;
        }

        public string GetFormattedClock()
        {
            int hours = Mathf.FloorToInt(currentHour);
            int mins = Mathf.FloorToInt((currentHour - hours) * 60f);
            return $"{hours:00}:{mins:00}";
        }

        private void Update()
        {
            float speedMult = GameSessionConfig.DayNightSpeedMultiplier;
            if (speedMult > 0.001f)
            {
                currentHour = Mathf.Repeat(currentHour + (hoursPerRealMinute / 60f) * speedMult * Time.deltaTime, 24f);
            }

            UpdateLightingImmediate();
        }

        private void UpdateLightingImmediate()
        {
            // Normalized sun height: peaks at noon (12:00), lowest at midnight (0:00)
            float dayAngle = ((currentHour - 6f) / 24f) * 360f;
            float sunElevation = Mathf.Sin(((currentHour - 6f) / 24f) * Mathf.PI * 2f);
            float dayFactor = Mathf.Clamp01((sunElevation + 0.18f) / 0.65f);
            float sunsetFactor = Mathf.Clamp01(1f - Mathf.Abs(sunElevation - 0.06f) * 4.2f);
            float nightFactor = 1f - dayFactor;

            if (_sunLight != null)
            {
                _sunLight.transform.rotation = Quaternion.Euler(Mathf.Clamp(dayAngle, -15f, 195f), 38f, 0f);
                Color daySun = new Color(1.0f, 0.96f, 0.88f);
                Color sunsetSun = new Color(1.0f, 0.64f, 0.36f);
                Color moonTint = new Color(0.55f, 0.68f, 0.95f);

                Color sunCol = Color.Lerp(moonTint, daySun, dayFactor);
                sunCol = Color.Lerp(sunCol, sunsetSun, sunsetFactor * 0.7f);
                _sunLight.color = sunCol;
                _sunLight.intensity = Mathf.Lerp(0.32f, 1.38f, dayFactor);
            }

            // Ambient & stylized sky backdrop colors
            Color daySky = new Color(0.45f, 0.78f, 0.98f);
            Color sunsetSky = new Color(0.96f, 0.56f, 0.42f);
            Color nightSky = new Color(0.08f, 0.11f, 0.24f);
            Color skyColor = Color.Lerp(nightSky, daySky, dayFactor);
            skyColor = Color.Lerp(skyColor, sunsetSky, sunsetFactor * 0.65f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.18f, 0.24f, 0.42f), new Color(0.68f, 0.84f, 0.98f), dayFactor);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.15f, 0.17f, 0.26f), new Color(0.92f, 0.86f, 0.76f), dayFactor);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(0.10f, 0.10f, 0.14f), new Color(0.44f, 0.48f, 0.40f), dayFactor);

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 44f;
            RenderSettings.fogEndDistance = 128f;
            RenderSettings.fogColor = Color.Lerp(skyColor, Color.white, 0.15f * dayFactor);

            Camera mainCam = Camera.main;
            if (mainCam != null)
            {
                mainCam.clearFlags = CameraClearFlags.SolidColor;
                mainCam.backgroundColor = skyColor;
            }

            // Streetlamp and festival lantern glow ramp
            float glowWeight = Mathf.Lerp(0.28f, 2.2f, nightFactor);
            for (int i = 0; i < _nightPointLights.Count; i++)
            {
                if (_nightPointLights[i] != null)
                {
                    _nightPointLights[i].intensity = Mathf.Lerp(0.15f, 2.4f, nightFactor);
                }
            }

            for (int i = 0; i < _nightEmissiveMaterials.Count; i++)
            {
                Material mat = _nightEmissiveMaterials[i];
                if (mat != null && mat.HasProperty(EmissionColorId))
                {
                    mat.SetColor(EmissionColorId, _nightEmissiveBaseColors[i] * glowWeight);
                }
            }
        }
    }
}
