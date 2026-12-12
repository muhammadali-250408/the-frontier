using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Stand-in for the sky module: a simple sun arc from the game clock (sunrise about 06:00, sunset about 18:00,
    /// rising in the east (+X), highest in the south (-Z) at noon at <see cref="NoonElevationDegrees"/>). Moon sits
    /// opposite the sun; phase advances one cycle per 29.53 days. Cloud cover from the weather service dims the sun.
    /// Not astronomically accurate; the real WS5.1 module replaces it.
    /// </summary>
    public sealed class FakeSkyService : ISkyService
    {
        public const float SynodicMonthDays = 29.53f;

        private readonly IGameClock _clock;
        private readonly IWeatherService _weather;

        public FakeSkyService(IGameClock clock, IWeatherService weather = null)
        {
            _clock = clock;
            _weather = weather;
        }

        /// <summary>Sun elevation at noon, degrees (about 45 for an autumn day at 45°N).</summary>
        public float NoonElevationDegrees { get; set; } = 45f;

        /// <summary>Moon phase at day 0 (0 = new, 0.5 = full).</summary>
        public float StartMoonPhase01 { get; set; } = 0.5f;

        private float DayFraction => _clock != null ? _clock.DayFraction01 : 0.5f;

        public Vector3 SunDirection => DirectionFor(DayFraction);

        public Vector3 MoonDirection => DirectionFor(Mathf.Repeat(DayFraction + 0.5f, 1f));

        public float SunIntensity01
        {
            get
            {
                float elevation = SunDirection.y;
                float clear = Mathf.Clamp01(elevation * 3f); // fades in over the first ~20° of elevation
                float cloud = _weather != null ? _weather.Current.CloudCover01 : 0f;
                return clear * (1f - 0.8f * cloud);
            }
        }

        public float MoonPhase01
        {
            get
            {
                int day = _clock != null ? _clock.DayIndex : 0;
                return Mathf.Repeat(StartMoonPhase01 + (day + DayFraction) / SynodicMonthDays, 1f);
            }
        }

        public float AmbientLight01
        {
            get
            {
                float moonFull = 1f - Mathf.Abs(MoonPhase01 - 0.5f) * 2f; // 1 at full moon
                float moon = Mathf.Clamp01(MoonDirection.y * 3f) * moonFull * 0.08f;
                float sky = Mathf.Clamp01((SunDirection.y + 0.1f) * 4f); // twilight glow
                float cloud = _weather != null ? _weather.Current.CloudCover01 : 0f;
                return Mathf.Clamp01(Mathf.Max(sky * (1f - 0.5f * cloud), moon) + 0.01f);
            }
        }

        public bool IsNight => SunDirection.y < 0f;

        /// <summary>Direction toward a body whose daily arc is centred on <paramref name="dayFraction"/> = 0.5.</summary>
        public Vector3 DirectionFor(float dayFraction)
        {
            // Hour angle: 0 at noon, ±π at midnight.
            float hourAngle = (dayFraction - 0.5f) * 2f * Mathf.PI;
            float maxElev = NoonElevationDegrees * Mathf.Deg2Rad;
            // Elevation follows cos(hourAngle) between -maxElev (midnight) and +maxElev (noon), zero at 06:00/18:00.
            float elevation = maxElev * Mathf.Cos(hourAngle);
            // Azimuth sweeps east (+X) at 06:00 through south (-Z) at noon to west (-X) at 18:00.
            float x = -Mathf.Sin(hourAngle);
            float z = -Mathf.Cos(hourAngle);
            var horizontal = new Vector3(x, 0f, z).normalized * Mathf.Cos(elevation);
            return new Vector3(horizontal.x, Mathf.Sin(elevation), horizontal.z).normalized;
        }
    }
}
