using System.Collections.Generic;
using UnityEngine;

namespace FakeWorld.Core
{
    /// <summary>
    /// Creates and caches stylized URP cartoon materials with graceful fallback across URP 17 and Standard shaders.
    /// </summary>
    public static class StylizedMaterialFactory
    {
        private static readonly Dictionary<string, Material> MaterialCache = new Dictionary<string, Material>();
        private static Shader _cachedOpaqueShader;
        private static Shader _cachedUrpLitShader;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        /// <summary>
        /// Resolves the best available stylized cartoon shader in Unity 6 URP.
        /// </summary>
        public static Shader GetStylizedOpaqueShader()
        {
            if (_cachedOpaqueShader != null)
            {
                return _cachedOpaqueShader;
            }

            _cachedOpaqueShader = Shader.Find("FakeWorld/StylizedCartoonURP");
            if (_cachedOpaqueShader == null)
            {
                _cachedOpaqueShader = GetUrpLitShader();
            }

            return _cachedOpaqueShader;
        }

        /// <summary>
        /// Resolves Unity 6 URP Lit or Simple Lit shader, falling back safely to Standard if URP is not active yet.
        /// </summary>
        public static Shader GetUrpLitShader()
        {
            if (_cachedUrpLitShader != null)
            {
                return _cachedUrpLitShader;
            }

            _cachedUrpLitShader = Shader.Find("Universal Render Pipeline/Lit");
            if (_cachedUrpLitShader == null)
            {
                _cachedUrpLitShader = Shader.Find("Universal Render Pipeline/Simple Lit");
            }
            if (_cachedUrpLitShader == null)
            {
                _cachedUrpLitShader = Shader.Find("Standard");
            }

            return _cachedUrpLitShader;
        }

        /// <summary>
        /// Returns a cached stylized opaque material for the specified color and smoothness.
        /// </summary>
        public static Material GetColor(Color color, float smoothness = 0.25f, bool preferLit = false)
        {
            string key = $"opaque_{ColorUtility.ToHtmlStringRGBA(color)}_{smoothness:F2}_{preferLit}";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Shader shader = preferLit ? GetUrpLitShader() : GetStylizedOpaqueShader();
            Material mat = new Material(shader)
            {
                name = $"FW_Mat_{ColorUtility.ToHtmlStringRGB(color)}"
            };

            ApplyBaseColor(mat, color);
            if (mat.HasProperty(SmoothnessId))
            {
                mat.SetFloat(SmoothnessId, smoothness);
            }
            if (mat.HasProperty(MetallicId))
            {
                mat.SetFloat(MetallicId, 0.0f);
            }

            MaterialCache[key] = mat;
            return mat;
        }

        /// <summary>
        /// Returns a cached glowing emissive material for lanterns, streetlamps, and festival decorations.
        /// </summary>
        public static Material GetEmissive(Color baseColor, Color emissionColor, float emissionIntensity = 1.8f)
        {
            string key = $"emit_{ColorUtility.ToHtmlStringRGB(baseColor)}_{ColorUtility.ToHtmlStringRGB(emissionColor)}_{emissionIntensity:F1}";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = new Material(GetStylizedOpaqueShader())
            {
                name = $"FW_Emit_{ColorUtility.ToHtmlStringRGB(emissionColor)}"
            };

            ApplyBaseColor(mat, baseColor);
            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emissionColor * emissionIntensity);
            }

            MaterialCache[key] = mat;
            return mat;
        }

        /// <summary>
        /// Creates a fresh non-cached emissive material instance for dynamic day/night lantern control.
        /// </summary>
        public static Material CreateDynamicEmissiveInstance(Color baseColor, Color emissionColor)
        {
            Material mat = new Material(GetStylizedOpaqueShader())
            {
                name = "FW_DynamicEmissive"
            };

            ApplyBaseColor(mat, baseColor);
            if (mat.HasProperty(EmissionColorId))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor(EmissionColorId, emissionColor);
            }

            return mat;
        }

        /// <summary>
        /// Returns a vibrant stylized water material for Hoan Kiem Emerald Lake.
        /// </summary>
        public static Material GetWaterMaterial(Color waterColor)
        {
            string key = $"water_{ColorUtility.ToHtmlStringRGBA(waterColor)}";
            if (MaterialCache.TryGetValue(key, out Material cached) && cached != null)
            {
                return cached;
            }

            Material mat = new Material(GetUrpLitShader())
            {
                name = "FW_Mat_EmeraldLakeWater"
            };

            ApplyBaseColor(mat, waterColor);
            if (mat.HasProperty(SmoothnessId))
            {
                mat.SetFloat(SmoothnessId, 0.88f);
            }
            if (mat.HasProperty(MetallicId))
            {
                mat.SetFloat(MetallicId, 0.08f);
            }

            MaterialCache[key] = mat;
            return mat;
        }

        public static Color ParseHex(string hex, Color fallback)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return fallback;
            }

            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : fallback;
        }

        private static void ApplyBaseColor(Material mat, Color color)
        {
            if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, color);
            }
            if (mat.HasProperty(ColorId))
            {
                mat.SetColor(ColorId, color);
            }
        }
    }
}
