using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// One data-driven ambience layer: "ambience.sonoran.cicadas_midday", "ambience.pnw.varied_thrush_fog",
    /// "ambience.any.rain_on_canopy". The ambience service plays every layer whose <see cref="Weight01"/> is above 0:
    /// an optional looping bed plus randomly placed one-shots around the listener. No hand-placed emitters needed.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/Audio/Ambience Layer", fileName = "Ambience_New", order = 1)]
    public class AmbienceLayerDefinition : Definition
    {
        public const string Prefix = "ambience";

        [SerializeField] private SoundscapeLayer layer = SoundscapeLayer.Biophony;

        [Range(0f, 1f)]
        [SerializeField] private float volume01 = 1f;

        [Header("Where and when")]
        [Tooltip("Biome ids this layer plays in, e.g. biome.sw_sonoran_desert. Empty = every habitat.")]
        [SerializeField] private List<string> habitatIds = new List<string>();

        [SerializeField] private SeasonMask seasons = SeasonMask.All;

        [Tooltip("Start of the active window, hour 0..24. Start = end means all day; start > end wraps midnight.")]
        [Range(0f, 24f)]
        [SerializeField] private float startHour;

        [Range(0f, 24f)]
        [SerializeField] private float endHour;

        [Tooltip("Cross-fade length at each end of the window, hours.")]
        [Range(0f, 6f)]
        [SerializeField] private float fadeHours = 1f;

        [Header("Weather")]
        [Tooltip("Weather kinds this layer plays in. Empty = any.")]
        [SerializeField] private List<WeatherKind> weatherKinds = new List<WeatherKind>();

        [Tooltip("Air temperature range, °C. Max below min = no upper limit.")]
        [SerializeField] private float minTemperatureC = -60f;
        [SerializeField] private float maxTemperatureC = -61f;

        [Tooltip("Wind speed range, m/s. Max below min = no upper limit.")]
        [SerializeField] private float minWindMetresPerSecond;
        [SerializeField] private float maxWindMetresPerSecond = -1f;

        [Tooltip("Precipitation range 0..1. Max below min = no upper limit.")]
        [SerializeField] private float minPrecipitation01;
        [SerializeField] private float maxPrecipitation01 = -1f;

        [Header("Ecosystem")]
        [Tooltip("Animals go quiet after gunshots or near predators. On for most biophony, off for wind and rain.")]
        [SerializeField] private bool silencedByThreat = true;

        [Header("Sound")]
        [Tooltip("Looping bed (must be a looping audio event). Optional.")]
        [SerializeField] private AudioEventDefinition bed;

        [Tooltip("One-shots scattered around the listener (single calls, twig snaps). Optional.")]
        [SerializeField] private List<AudioEventDefinition> scatter = new List<AudioEventDefinition>();

        [Tooltip("Average scattered one-shots per minute at full weight.")]
        [Min(0f)]
        [SerializeField] private float scatterPerMinute = 4f;

        [Min(0f)]
        [SerializeField] private float scatterMinMetres = 15f;

        [Min(0f)]
        [SerializeField] private float scatterMaxMetres = 120f;

        public override string IdPrefix => Prefix;

        public SoundscapeLayer Layer => layer;
        public float Volume01 => volume01;
        public IReadOnlyList<string> HabitatIds => habitatIds;
        public SeasonMask Seasons => seasons;
        public float StartHour => startHour;
        public float EndHour => endHour;
        public float FadeHours => fadeHours;
        public IReadOnlyList<WeatherKind> WeatherKinds => weatherKinds;
        public bool SilencedByThreat => silencedByThreat;
        public AudioEventDefinition Bed => bed;
        public IReadOnlyList<AudioEventDefinition> Scatter => scatter;
        public float ScatterPerMinute => scatterPerMinute;
        public float ScatterMinMetres => scatterMinMetres;
        public float ScatterMaxMetres => scatterMaxMetres;

        /// <summary>True if this layer has no habitat filter or lists <paramref name="habitat"/>.</summary>
        public bool MatchesHabitat(BiomeId habitat)
        {
            if (habitatIds.Count == 0) return true;
            if (habitat.IsNone) return false;
            for (int i = 0; i < habitatIds.Count; i++)
                if (string.Equals(habitatIds[i], habitat.Value, System.StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>True if the weather filters (kind, temperature, wind, precipitation) all pass.</summary>
        public bool MatchesWeather(WeatherState weather)
        {
            if (weatherKinds.Count > 0 && !weatherKinds.Contains(weather.Kind)) return false;
            if (!AmbienceRules.InRange(weather.AirTemperatureC, minTemperatureC, maxTemperatureC)) return false;
            if (!AmbienceRules.InRange(weather.WindSpeedMetresPerSecond, minWindMetresPerSecond, maxWindMetresPerSecond)) return false;
            if (!AmbienceRules.InRange(weather.Precipitation01, minPrecipitation01, maxPrecipitation01)) return false;
            return true;
        }

        /// <summary>
        /// Target volume 0..1 for this layer in <paramref name="ctx"/>: 0 if habitat, season or weather rule it out,
        /// otherwise <see cref="Volume01"/> × the time-of-day window, × wildlife activity for biophony,
        /// × (1 - hush) if <see cref="SilencedByThreat"/>. Pure function, no allocation.
        /// </summary>
        public float Weight01(in AmbienceContext ctx)
        {
            if (!MatchesHabitat(ctx.Habitat)) return 0f;
            if (!seasons.Contains(ctx.Season)) return 0f;
            if (!MatchesWeather(ctx.Weather)) return 0f;

            float w = volume01 * AmbienceRules.HourWindowWeight(ctx.Hour, startHour, endHour, fadeHours);
            if (layer == SoundscapeLayer.Biophony) w *= Mathf.Clamp01(ctx.WildlifeActivity01);
            if (silencedByThreat) w *= 1f - Mathf.Clamp01(ctx.Hush01);
            return Mathf.Clamp01(w);
        }

        public override void Validate(List<string> errors)
        {
            base.Validate(errors);
            if (bed == null && scatter.Count == 0) errors.Add($"{Describe()}: needs a bed, scatter sounds, or both.");
            if (bed != null && !bed.Loop) errors.Add($"{Describe()}: bed '{bed.Id}' must be a looping audio event.");
            for (int i = 0; i < scatter.Count; i++)
            {
                if (scatter[i] == null) errors.Add($"{Describe()}: scatter {i} is empty.");
                else if (scatter[i].Loop) errors.Add($"{Describe()}: scatter '{scatter[i].Id}' must not loop.");
            }
            if (scatter.Count > 0 && scatterMaxMetres < scatterMinMetres)
                errors.Add($"{Describe()}: scatterMaxMetres must be >= scatterMinMetres.");
            if (seasons == SeasonMask.None) errors.Add($"{Describe()}: plays in no season.");
            var seen = new HashSet<string>();
            foreach (var h in habitatIds)
            {
                if (!DefinitionIds.HasPrefix(h, "biome")) errors.Add($"{Describe()}: habitat '{h}' must be a biome id like 'biome.pnw_douglas_fir'.");
                else if (!seen.Add(h)) errors.Add($"{Describe()}: duplicate habitat '{h}'.");
            }
        }

        /// <summary>For tests and editor tooling only.</summary>
        public void SetForAuthoring(SoundscapeLayer layer, float startHour, float endHour, float fadeHours = 1f,
            SeasonMask seasons = SeasonMask.All, bool silencedByThreat = true, float volume01 = 1f)
        {
            this.layer = layer;
            this.startHour = startHour;
            this.endHour = endHour;
            this.fadeHours = fadeHours;
            this.seasons = seasons;
            this.silencedByThreat = silencedByThreat;
            this.volume01 = volume01;
        }

        /// <summary>For tests and editor tooling only. Pass max below min for no upper limit.</summary>
        public void SetWeatherForAuthoring(float minTemperatureC, float maxTemperatureC, float minWind, float maxWind,
            float minPrecipitation01, float maxPrecipitation01, params WeatherKind[] kinds)
        {
            this.minTemperatureC = minTemperatureC;
            this.maxTemperatureC = maxTemperatureC;
            minWindMetresPerSecond = minWind;
            maxWindMetresPerSecond = maxWind;
            this.minPrecipitation01 = minPrecipitation01;
            this.maxPrecipitation01 = maxPrecipitation01;
            weatherKinds.Clear();
            if (kinds != null) weatherKinds.AddRange(kinds);
        }

        /// <summary>For tests and editor tooling only.</summary>
        public void AddHabitatForAuthoring(string habitatId) => habitatIds.Add(habitatId);

        /// <summary>For tests and editor tooling only.</summary>
        public void SetSoundsForAuthoring(AudioEventDefinition bed, params AudioEventDefinition[] scatter)
        {
            this.bed = bed;
            this.scatter.Clear();
            if (scatter != null) this.scatter.AddRange(scatter);
        }
    }
}
