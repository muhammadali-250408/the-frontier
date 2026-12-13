using UnityEngine;
using UnityEngine.SceneManagement;

namespace Frontier.Game.Rendering
{
    /// <summary>
    /// Picks the quality tier on first launch, remembers the player's choice, and keeps the
    /// camera far clip and minimum fog density in step with the active tier.
    /// Everything else per tier lives in the URP asset and Quality Settings level the builder made.
    /// </summary>
    public static class QualityTierRuntime
    {
        static bool _hooked;
        static float _weatherFogDensity;

        /// <summary>
        /// Extra fog the weather wants (haze, rain, snow), as an exponential-squared density.
        /// The applied density is the larger of this and the tier's minimum, so lowering the tier
        /// never lets terrain pop at the far clip and raising it never leaves stale fog behind.
        /// </summary>
        public static float WeatherFogDensity
        {
            get => _weatherFogDensity;
            set { _weatherFogDensity = Mathf.Max(0f, value); ApplyCameraAndFog(); }
        }

        public static QualityTier Current =>
            QualitySettings.GetQualityLevel() is var i && i >= 0 && i < QualityTiers.All.Length
                ? (QualityTier)i
                : QualityTier.Medium;

        public static QualityTierSpec CurrentSpec => QualityTiers.Get(Current);

        /// <summary>Called by the settings menu. Saves the choice so the auto-pick never overrides it.</summary>
        public static void SetTier(QualityTier tier)
        {
            PlayerPrefs.SetInt(QualityTiers.PlayerPrefsKey, (int)tier);
            PlayerPrefs.Save();
            QualitySettings.SetQualityLevel((int)tier, applyExpensiveChanges: true);
            ApplyCameraAndFog();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (QualitySettings.count != QualityTiers.All.Length)
            {
                Debug.LogWarning($"[Frontier] Expected {QualityTiers.All.Length} quality levels, found {QualitySettings.count}. " +
                                 "Run Frontier > Rendering > Build Quality Tiers.");
                return;
            }

            // In the editor, respect the level picked in Project Settings > Quality.
            if (!Application.isEditor)
            {
                var tier = PlayerPrefs.HasKey(QualityTiers.PlayerPrefsKey)
                    ? (QualityTier)Mathf.Clamp(PlayerPrefs.GetInt(QualityTiers.PlayerPrefsKey), 0, QualityTiers.All.Length - 1)
                    : QualityTiers.Suggest(SystemInfo.graphicsDeviceName, SystemInfo.graphicsMemorySize);
                if ((int)tier != QualitySettings.GetQualityLevel())
                    QualitySettings.SetQualityLevel((int)tier, applyExpensiveChanges: true);
            }

            if (_hooked) return;
            _hooked = true;
            SceneManager.sceneLoaded += (_, __) => ApplyCameraAndFog();
            QualitySettings.activeQualityLevelChanged += (_, __) => ApplyCameraAndFog();
        }

        /// <summary>Also call this after spawning a new main camera.</summary>
        public static void ApplyCameraAndFog()
        {
            var spec = CurrentSpec;
            var cam = Camera.main;
            if (cam != null)
                cam.farClipPlane = spec.FarClip;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = Mathf.Max(spec.MinFogDensity, _weatherFogDensity);
        }
    }
}
