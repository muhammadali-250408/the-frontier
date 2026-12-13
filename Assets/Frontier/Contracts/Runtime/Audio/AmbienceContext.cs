using Frontier.Core;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Everything ambience depends on at the listener: habitat, time, season, weather and the state of the local
    /// ecosystem. The ambience service builds one per update; <see cref="AmbienceLayerDefinition.Weight01"/> turns it
    /// into a target volume per layer. Pure data, safe to copy.
    /// </summary>
    public struct AmbienceContext
    {
        /// <summary>
        /// Biome at the listener, e.g. "biome.pnw_douglas_fir". <see cref="BiomeId.None"/> = unknown, which only
        /// matches layers with no habitat filter.
        /// </summary>
        public BiomeId Habitat;

        /// <summary>Hour of day 0..24 (6.5 = 06:30).</summary>
        public float Hour;

        public Season Season;

        public WeatherState Weather;

        /// <summary>World position of the listener (usually the camera), metres.</summary>
        public Vector3 ListenerPosition;

        /// <summary>How enclosed the listener is: 0 outdoors, 1 inside a closed cabin. Drives muffling, not layer choice.</summary>
        public float Enclosure01;

        /// <summary>
        /// How lively the local animal population is: 1 normal, 0 empty (hunted out, or a population crash).
        /// Set by the wildlife module from <see cref="IPopulationService"/>. Scales <see cref="SoundscapeLayer.Biophony"/>.
        /// </summary>
        public float WildlifeActivity01;

        /// <summary>
        /// How hushed the animals are right now: 0 normal, 1 dead silent (just after a gunshot, a cougar nearby).
        /// Layers with <see cref="AmbienceLayerDefinition.SilencedByThreat"/> are scaled by 1 - Hush01.
        /// </summary>
        public float Hush01;

        /// <summary>Context with normal wildlife, no hush, outdoors.</summary>
        public static AmbienceContext Create(BiomeId habitat, float hour, Season season, WeatherState weather, Vector3 listenerPosition)
        {
            return new AmbienceContext
            {
                Habitat = habitat,
                Hour = Mathf.Repeat(hour, 24f),
                Season = season,
                Weather = weather,
                ListenerPosition = listenerPosition,
                Enclosure01 = 0f,
                WildlifeActivity01 = 1f,
                Hush01 = 0f,
            };
        }

        /// <summary>Reads hour and season from <paramref name="clock"/> (null = noon in summer).</summary>
        public static AmbienceContext FromClock(BiomeId habitat, IGameClock clock, WeatherState weather, Vector3 listenerPosition)
        {
            float hour = clock != null ? clock.DayFraction01 * 24f : 12f;
            Season season = clock != null ? clock.Season : Season.Summer;
            return Create(habitat, hour, season, weather, listenerPosition);
        }
    }

    /// <summary>Shared maths for ambience layer weights, so the real service, the fake and tests agree.</summary>
    public static class AmbienceRules
    {
        /// <summary>
        /// 1 inside the window [<paramref name="startHour"/>, <paramref name="endHour"/>), 0 outside, with a linear
        /// fade of <paramref name="fadeHours"/> centred on each edge. Windows wrap midnight when start &gt; end
        /// (20 → 5 is a night chorus). start == end means all day.
        /// </summary>
        public static float HourWindowWeight(float hour, float startHour, float endHour, float fadeHours)
        {
            hour = Mathf.Repeat(hour, 24f);
            startHour = Mathf.Repeat(startHour, 24f);
            endHour = Mathf.Repeat(endHour, 24f);
            if (Mathf.Approximately(startHour, endHour)) return 1f;

            float length = Mathf.Repeat(endHour - startHour, 24f);
            // Keep the faded window shorter than a day so the two fades never overlap across midnight.
            float fade = Mathf.Clamp(fadeHours, 0f, Mathf.Min(length, 24f - length));
            if (fade <= 0f) return Mathf.Repeat(hour - startHour, 24f) < length ? 1f : 0f;

            // u is measured from half a fade before the start edge; the faded window spans [0, length + fade].
            float u = Mathf.Repeat(hour - startHour + fade * 0.5f, 24f);
            float rise = Mathf.Clamp01(u / fade);
            float fall = Mathf.Clamp01((length + fade - u) / fade);
            return Mathf.Min(rise, fall);
        }

        /// <summary>True if <paramref name="value"/> is inside [min, max]. max &lt; min means no upper limit.</summary>
        public static bool InRange(float value, float min, float max)
        {
            if (value < min) return false;
            return max < min || value <= max;
        }
    }

    /// <summary>One ambience layer and how loud it currently is, for debug overlays and tests.</summary>
    public struct ActiveAmbienceLayer
    {
        public string LayerId;
        public SoundscapeLayer Layer;
        /// <summary>Target volume 0..1 from <see cref="AmbienceLayerDefinition.Weight01"/>.</summary>
        public float Weight01;
    }
}
