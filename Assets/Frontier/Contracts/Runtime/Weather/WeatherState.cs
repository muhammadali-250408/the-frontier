using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>Kind of falling precipitation.</summary>
    public enum PrecipitationType
    {
        None = 0,
        Rain = 1,
        Snow = 2,
        Sleet = 3,
        Hail = 4,
    }

    /// <summary>Broad label for the current weather, for audio, UI, NPC talk and debug. Simulation uses the numbers in <see cref="WeatherState"/>.</summary>
    public enum WeatherKind
    {
        Clear = 0,
        PartlyCloudy = 1,
        Overcast = 2,
        Fog = 3,
        Drizzle = 4,
        Rain = 5,
        Thunderstorm = 6,
        Snow = 7,
        Blizzard = 8,
        DustStorm = 9,
        Heatwave = 10,
    }

    /// <summary>
    /// Weather at one place and time. Pure data, safe to copy. Frozen in Phase 0: almost every module reads it.
    /// </summary>
    /// <remarks>
    /// Units: temperatures in °C, wind in metres per second in Unity world space (X east, Z north, Y up; the vector
    /// points where the wind blows TO), every *01 field is clamped 0..1.
    /// </remarks>
    [Serializable]
    public struct WeatherState
    {
        public WeatherKind Kind;

        /// <summary>Air temperature at 2 m height, °C.</summary>
        public float AirTemperatureC;

        /// <summary>Relative humidity 0..1.</summary>
        public float Humidity01;

        /// <summary>Sky covered by cloud 0..1.</summary>
        public float CloudCover01;

        /// <summary>Precipitation intensity 0..1 (1 = heaviest the region gets).</summary>
        public float Precipitation01;

        public PrecipitationType PrecipType;

        /// <summary>Wind velocity, m/s, world space, direction the air moves toward.</summary>
        public Vector3 WindMetresPerSecond;

        /// <summary>Visibility 0..1 (1 = clear to the horizon, 0 = whiteout or dense fog).</summary>
        public float Visibility01;

        /// <summary>How wet exposed ground and foliage are, 0..1. Lags precipitation (dries over hours).</summary>
        public float SurfaceWetness01;

        /// <summary>Snow lying on the ground, metres.</summary>
        public float SnowDepthMetres;

        /// <summary>Lightning strikes per minute near the sampled point (0 when no storm).</summary>
        public float LightningPerMinute;

        public float WindSpeedMetresPerSecond => WindMetresPerSecond.magnitude;

        /// <summary>A mild, clear autumn day in the Pacific Northwest. The default for fakes and tests.</summary>
        public static WeatherState MildClear => new WeatherState
        {
            Kind = WeatherKind.Clear,
            AirTemperatureC = 14f,
            Humidity01 = 0.55f,
            CloudCover01 = 0.1f,
            Precipitation01 = 0f,
            PrecipType = PrecipitationType.None,
            WindMetresPerSecond = new Vector3(2f, 0f, 1f),
            Visibility01 = 1f,
            SurfaceWetness01 = 0f,
            SnowDepthMetres = 0f,
            LightningPerMinute = 0f,
        };

        /// <summary>Returns a copy with every *01 field clamped to 0..1 and non-negative depths.</summary>
        public WeatherState Clamped()
        {
            var s = this;
            s.Humidity01 = Mathf.Clamp01(s.Humidity01);
            s.CloudCover01 = Mathf.Clamp01(s.CloudCover01);
            s.Precipitation01 = Mathf.Clamp01(s.Precipitation01);
            s.Visibility01 = Mathf.Clamp01(s.Visibility01);
            s.SurfaceWetness01 = Mathf.Clamp01(s.SurfaceWetness01);
            s.SnowDepthMetres = Mathf.Max(0f, s.SnowDepthMetres);
            s.LightningPerMinute = Mathf.Max(0f, s.LightningPerMinute);
            if (s.Precipitation01 <= 0f) s.PrecipType = PrecipitationType.None;
            return s;
        }

        /// <summary>Linear blend between two states (fronts, transitions). Kind and PrecipType switch at t = 0.5.</summary>
        public static WeatherState Lerp(WeatherState a, WeatherState b, float t)
        {
            t = Mathf.Clamp01(t);
            return new WeatherState
            {
                Kind = t < 0.5f ? a.Kind : b.Kind,
                AirTemperatureC = Mathf.Lerp(a.AirTemperatureC, b.AirTemperatureC, t),
                Humidity01 = Mathf.Lerp(a.Humidity01, b.Humidity01, t),
                CloudCover01 = Mathf.Lerp(a.CloudCover01, b.CloudCover01, t),
                Precipitation01 = Mathf.Lerp(a.Precipitation01, b.Precipitation01, t),
                PrecipType = t < 0.5f ? a.PrecipType : b.PrecipType,
                WindMetresPerSecond = Vector3.Lerp(a.WindMetresPerSecond, b.WindMetresPerSecond, t),
                Visibility01 = Mathf.Lerp(a.Visibility01, b.Visibility01, t),
                SurfaceWetness01 = Mathf.Lerp(a.SurfaceWetness01, b.SurfaceWetness01, t),
                SnowDepthMetres = Mathf.Lerp(a.SnowDepthMetres, b.SnowDepthMetres, t),
                LightningPerMinute = Mathf.Lerp(a.LightningPerMinute, b.LightningPerMinute, t),
            };
        }
    }
}
