using System;

namespace Frontier.Game.Rendering
{
    /// <summary>The three quality tiers. The int value is the Quality Settings level index.</summary>
    public enum QualityTier
    {
        Low = 0,
        Medium = 1,
        High = 2,
    }

    /// <summary>URP rendering path (mirrors UnityEngine.Rendering.Universal.RenderingMode values).</summary>
    public enum TierRenderingPath
    {
        Forward = 0,
        Deferred = 1,
        ForwardPlus = 2,
    }

    /// <summary>Upscaler used when renderScale is below 1 (mirrors URP UpscalingFilterSelection values).</summary>
    public enum TierUpscaler
    {
        Auto = 0,
        Linear = 1,
        Point = 2,
        FSR = 3,
        STP = 4,
    }

    /// <summary>URP soft shadow quality (mirrors URP SoftShadowQuality values; 0 = soft shadows off here).</summary>
    public enum TierSoftShadows
    {
        Off = 0,
        Low = 1,
        Medium = 2,
        High = 3,
    }

    /// <summary>
    /// Every number that differs between tiers, in one place, as plain data.
    /// The editor builder writes these into URP assets and Quality Settings; the runtime
    /// applier uses the camera and fog values. Change numbers here, then run
    /// Frontier > Rendering > Build Quality Tiers. See docs/rendering/quality-tiers.md.
    /// </summary>
    [Serializable]
    public sealed class QualityTierSpec
    {
        public QualityTier Tier;
        public string Name;

        // URP pipeline asset
        public TierRenderingPath RenderingPath;
        public float RenderScale;
        public TierUpscaler Upscaler;
        public int Msaa;                  // 1, 2, 4 or 8
        public bool Hdr;
        public bool DepthTexture;
        public bool OpaqueTexture;
        public int MaxAdditionalLights;   // per object; only used by the Forward path (Forward+ has no per-object limit)
        public bool AdditionalLightShadows;
        public bool LodCrossFade;

        // Main light shadows
        public float ShadowDistance;      // metres
        public int ShadowCascades;        // 1 to 4
        public float[] CascadeSplits;     // fractions of ShadowDistance, length ShadowCascades - 1
        public int ShadowResolution;      // main light shadow map size
        public TierSoftShadows SoftShadows;

        // Quality Settings (engine side)
        public float LodBias;
        public int TextureMipmapLimit;    // 0 = full resolution, 1 = half
        public bool AnisotropicForceOn;
        public bool RealtimeReflectionProbes;
        public bool SoftParticles;
        public int ParticleRaycastBudget;
        public int SkinWeights;           // 1, 2, 4 or 255 (unlimited)
        public int StreamingMipmapBudgetMb;
        public int VSyncCount;

        // Terrain (Quality Settings terrain overrides)
        public float TerrainPixelError;
        public float TerrainBasemapDistance;
        public float TerrainDetailDensity; // 0..1
        public float TerrainDetailDistance;
        public float TerrainTreeDistance;
        public float TerrainBillboardStart;
        public float TerrainFadeLength;
        public int TerrainMaxMeshTrees;

        // Camera and fog (applied at runtime)
        public float FarClip;             // metres

        /// <summary>
        /// Exponential-squared fog density that leaves about 2% of the scene colour at the far clip,
        /// so terrain never visibly ends. Weather may raise it (haze, rain) but should not go below it.
        /// </summary>
        public float MinFogDensity => FogDensityForFarClip(FarClip);

        /// <summary>exp(-(d * density)^2) = 0.02 at d = farClip.</summary>
        public static float FogDensityForFarClip(float farClip)
        {
            if (farClip <= 0f) throw new ArgumentOutOfRangeException(nameof(farClip));
            return (float)(Math.Sqrt(-Math.Log(0.02)) / farClip);
        }
    }

    /// <summary>The shipped tier values.</summary>
    public static class QualityTiers
    {
        public const string PlayerPrefsKey = "frontier.quality.tier";

        /// <summary>
        /// Low: integrated graphics laptops (Intel Iris Xe / UHD, AMD Radeon Vega and 600M/700M iGPUs).
        /// Aim: 30+ fps at 1080p output, rendering internally at 75% and upscaling with FSR 1.
        /// </summary>
        public static readonly QualityTierSpec Low = new QualityTierSpec
        {
            Tier = QualityTier.Low,
            Name = "Low",
            RenderingPath = TierRenderingPath.Forward,
            RenderScale = 0.75f,
            Upscaler = TierUpscaler.FSR,
            Msaa = 1,
            Hdr = true,
            DepthTexture = true,
            OpaqueTexture = false,
            MaxAdditionalLights = 2,
            AdditionalLightShadows = false,
            LodCrossFade = false,
            ShadowDistance = 60f,
            ShadowCascades = 2,
            CascadeSplits = new[] { 0.25f },
            ShadowResolution = 1024,
            SoftShadows = TierSoftShadows.Off,
            LodBias = 0.7f,
            TextureMipmapLimit = 1,
            AnisotropicForceOn = false,
            RealtimeReflectionProbes = false,
            SoftParticles = false,
            ParticleRaycastBudget = 64,
            SkinWeights = 2,
            StreamingMipmapBudgetMb = 768,
            VSyncCount = 1,
            TerrainPixelError = 8f,
            TerrainBasemapDistance = 400f,
            TerrainDetailDensity = 0.4f,
            TerrainDetailDistance = 50f,
            TerrainTreeDistance = 800f,
            TerrainBillboardStart = 60f,
            TerrainFadeLength = 5f,
            TerrainMaxMeshTrees = 50,
            FarClip = 1000f,
        };

        /// <summary>Medium: GTX 1660 / RTX 3050 / RX 6600 class desktop or gaming laptop. 60 fps at 1080p.</summary>
        public static readonly QualityTierSpec Medium = new QualityTierSpec
        {
            Tier = QualityTier.Medium,
            Name = "Medium",
            RenderingPath = TierRenderingPath.ForwardPlus,
            RenderScale = 1f,
            Upscaler = TierUpscaler.Auto,
            Msaa = 2,
            Hdr = true,
            DepthTexture = true,
            OpaqueTexture = true,
            MaxAdditionalLights = 4,
            AdditionalLightShadows = true,
            LodCrossFade = true,
            ShadowDistance = 120f,
            ShadowCascades = 3,
            CascadeSplits = new[] { 0.12f, 0.35f },
            ShadowResolution = 2048,
            SoftShadows = TierSoftShadows.Medium,
            LodBias = 1f,
            TextureMipmapLimit = 0,
            AnisotropicForceOn = false,
            RealtimeReflectionProbes = true,
            SoftParticles = true,
            ParticleRaycastBudget = 256,
            SkinWeights = 4,
            StreamingMipmapBudgetMb = 1536,
            VSyncCount = 1,
            TerrainPixelError = 5f,
            TerrainBasemapDistance = 800f,
            TerrainDetailDensity = 0.7f,
            TerrainDetailDistance = 80f,
            TerrainTreeDistance = 1500f,
            TerrainBillboardStart = 100f,
            TerrainFadeLength = 10f,
            TerrainMaxMeshTrees = 150,
            FarClip = 2000f,
        };

        /// <summary>High: RTX 3060 Ti / RX 6700 and up. 60 fps at 1440p.</summary>
        public static readonly QualityTierSpec High = new QualityTierSpec
        {
            Tier = QualityTier.High,
            Name = "High",
            RenderingPath = TierRenderingPath.ForwardPlus,
            RenderScale = 1f,
            Upscaler = TierUpscaler.Auto,
            Msaa = 4,
            Hdr = true,
            DepthTexture = true,
            OpaqueTexture = true,
            MaxAdditionalLights = 8,
            AdditionalLightShadows = true,
            LodCrossFade = true,
            ShadowDistance = 200f,
            ShadowCascades = 4,
            CascadeSplits = new[] { 0.067f, 0.2f, 0.467f },
            ShadowResolution = 4096,
            SoftShadows = TierSoftShadows.High,
            LodBias = 1.5f,
            TextureMipmapLimit = 0,
            AnisotropicForceOn = true,
            RealtimeReflectionProbes = true,
            SoftParticles = true,
            ParticleRaycastBudget = 1024,
            SkinWeights = 4,
            StreamingMipmapBudgetMb = 3072,
            VSyncCount = 1,
            TerrainPixelError = 3f,
            TerrainBasemapDistance = 1200f,
            TerrainDetailDensity = 1f,
            TerrainDetailDistance = 120f,
            TerrainTreeDistance = 2500f,
            TerrainBillboardStart = 180f,
            TerrainFadeLength = 20f,
            TerrainMaxMeshTrees = 300,
            FarClip = 3000f,
        };

        public static readonly QualityTierSpec[] All = { Low, Medium, High };

        public static QualityTierSpec Get(QualityTier tier) => All[(int)tier];

        /// <summary>
        /// First-run guess from the GPU. Integrated or tiny-VRAM GPUs get Low, mid cards Medium, the rest High.
        /// The player can always change it; a saved choice wins over this guess.
        /// </summary>
        public static QualityTier Suggest(string gpuName, int vramMb)
        {
            var name = (gpuName ?? string.Empty).ToLowerInvariant();
            if (IsIntegrated(name) || vramMb > 0 && vramMb < 3000)
                return QualityTier.Low;
            if (vramMb > 0 && vramMb < 7000)
                return QualityTier.Medium;
            return vramMb <= 0 ? QualityTier.Medium : QualityTier.High;
        }

        static bool IsIntegrated(string name)
        {
            if (name.Contains("intel") && !name.Contains("arc")) return true; // UHD, Iris, HD Graphics
            if (name.Contains("vega") && !name.Contains("rx vega")) return true;
            // AMD APUs report "AMD Radeon(TM) Graphics" or "Radeon 780M" style names.
            if (name.Contains("radeon(tm) graphics") || name == "amd radeon graphics") return true;
            if (System.Text.RegularExpressions.Regex.IsMatch(name, @"radeon\s*(\(tm\)\s*)?\d{3}m\b")) return true;
            if (name.Contains("apple m")) return true;
            if (name.Contains("microsoft basic render") || name.Contains("llvmpipe") || name.Contains("swiftshader")) return true;
            return false;
        }
    }
}
