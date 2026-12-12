using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Stand-in for the Weather module. Holds one <see cref="WeatherState"/> you set directly or by kind;
    /// optionally adds a simple day/night temperature swing. <see cref="Sample"/> applies a standard lapse rate
    /// (-6.5 °C per 1000 m above y = 0). <see cref="Forecast"/> returns the current state.
    /// Debug commands: weather, weather.set &lt;kind&gt;, weather.temp &lt;°C&gt;, weather.wind &lt;m/s&gt; [degrees from north].
    /// </summary>
    public sealed class FakeWeatherService : IWeatherService
    {
        public const float LapseRateCPerMetre = -0.0065f;

        private readonly IGameClock _clock;
        private readonly IEventBus _events;
        private WeatherState _state = WeatherState.MildClear;

        public FakeWeatherService(IGameClock clock = null, IEventBus events = null)
        {
            _clock = clock;
            _events = events;
        }

        /// <summary>When true and a clock exists, temperature swings ±<see cref="DiurnalSwingC"/> around the set value (coldest 05:00, warmest 15:00).</summary>
        public bool DiurnalTemperature { get; set; } = true;

        public float DiurnalSwingC { get; set; } = 5f;

        /// <summary>The state as set, before the day/night swing.</summary>
        public WeatherState BaseState => _state;

        public WeatherState Current
        {
            get
            {
                var s = _state;
                if (DiurnalTemperature && _clock != null)
                {
                    // Peak at 15:00 (0.625), trough at 03:00; close enough to the real 05:00 trough for a fake.
                    float phase = (_clock.DayFraction01 - 0.625f) * 2f * Mathf.PI;
                    s.AirTemperatureC += DiurnalSwingC * Mathf.Cos(phase);
                }
                return s;
            }
        }

        public WeatherState Sample(Vector3 worldPos)
        {
            var s = Current;
            s.AirTemperatureC += LapseRateCPerMetre * Mathf.Max(0f, worldPos.y);
            return s;
        }

        public WeatherState Forecast(TimeSpan ahead) => Current;

        /// <summary>Set the weather directly. Publishes <see cref="WeatherFrontArrived"/> when the kind changes.</summary>
        public void Set(WeatherState state)
        {
            var from = _state.Kind;
            _state = state.Clamped();
            if (from != _state.Kind)
                _events?.Publish(new WeatherFrontArrived { From = from, To = _state.Kind, TransitionSeconds = 0f, PresetId = string.Empty });
        }

        /// <summary>Set one of the built-in example states for a kind.</summary>
        public void Set(WeatherKind kind) => Set(Example(kind));

        /// <summary>Plausible example values per kind (PNW / desert flavoured). For fakes and tests only.</summary>
        public static WeatherState Example(WeatherKind kind)
        {
            var s = WeatherState.MildClear;
            s.Kind = kind;
            switch (kind)
            {
                case WeatherKind.Clear: break;
                case WeatherKind.PartlyCloudy: s.CloudCover01 = 0.4f; break;
                case WeatherKind.Overcast: s.CloudCover01 = 1f; s.AirTemperatureC = 11f; s.Humidity01 = 0.8f; s.Visibility01 = 0.8f; break;
                case WeatherKind.Fog: s.CloudCover01 = 0.9f; s.AirTemperatureC = 8f; s.Humidity01 = 0.98f; s.Visibility01 = 0.15f; s.SurfaceWetness01 = 0.4f; s.WindMetresPerSecond = new Vector3(0.3f, 0f, 0.2f); break;
                case WeatherKind.Drizzle: s.CloudCover01 = 1f; s.AirTemperatureC = 10f; s.Humidity01 = 0.92f; s.Precipitation01 = 0.15f; s.PrecipType = PrecipitationType.Rain; s.Visibility01 = 0.7f; s.SurfaceWetness01 = 0.6f; break;
                case WeatherKind.Rain: s.CloudCover01 = 1f; s.AirTemperatureC = 9f; s.Humidity01 = 0.95f; s.Precipitation01 = 0.55f; s.PrecipType = PrecipitationType.Rain; s.Visibility01 = 0.5f; s.SurfaceWetness01 = 0.9f; s.WindMetresPerSecond = new Vector3(5f, 0f, 3f); break;
                case WeatherKind.Thunderstorm: s.CloudCover01 = 1f; s.AirTemperatureC = 12f; s.Humidity01 = 0.97f; s.Precipitation01 = 0.9f; s.PrecipType = PrecipitationType.Rain; s.Visibility01 = 0.3f; s.SurfaceWetness01 = 1f; s.WindMetresPerSecond = new Vector3(11f, 0f, 6f); s.LightningPerMinute = 3f; break;
                case WeatherKind.Snow: s.CloudCover01 = 1f; s.AirTemperatureC = -3f; s.Humidity01 = 0.85f; s.Precipitation01 = 0.5f; s.PrecipType = PrecipitationType.Snow; s.Visibility01 = 0.45f; s.SurfaceWetness01 = 0.3f; s.SnowDepthMetres = 0.15f; s.WindMetresPerSecond = new Vector3(2f, 0f, -1f); break;
                case WeatherKind.Blizzard: s.CloudCover01 = 1f; s.AirTemperatureC = -14f; s.Humidity01 = 0.8f; s.Precipitation01 = 1f; s.PrecipType = PrecipitationType.Snow; s.Visibility01 = 0.05f; s.SurfaceWetness01 = 0.2f; s.SnowDepthMetres = 0.6f; s.WindMetresPerSecond = new Vector3(16f, 0f, -9f); break;
                case WeatherKind.DustStorm: s.CloudCover01 = 0.3f; s.AirTemperatureC = 30f; s.Humidity01 = 0.1f; s.Visibility01 = 0.1f; s.WindMetresPerSecond = new Vector3(14f, 0f, 4f); break;
                case WeatherKind.Heatwave: s.CloudCover01 = 0f; s.AirTemperatureC = 41f; s.Humidity01 = 0.08f; s.Visibility01 = 0.9f; s.WindMetresPerSecond = new Vector3(1f, 0f, 0f); break;
            }
            return s;
        }

        /// <summary>Registers the weather.* debug commands.</summary>
        public void RegisterCommands(FakeContext ctx)
        {
            ctx.Command("weather", "weather - show the current weather", _ => Describe(Current));
            ctx.Command("weather.set", "weather.set <clear|partlycloudy|overcast|fog|drizzle|rain|thunderstorm|snow|blizzard|duststorm|heatwave>", args =>
            {
                string k = DebugCommandRegistry.Require(args, 0, "weather kind");
                if (!Enum.TryParse(k, true, out WeatherKind kind) || !Enum.IsDefined(typeof(WeatherKind), kind))
                    throw new DebugCommandException($"unknown weather '{k}'");
                Set(kind);
                return Describe(Current);
            });
            ctx.Command("weather.temp", "weather.temp <°C> - set the base air temperature", args =>
            {
                var s = _state; s.AirTemperatureC = DebugCommandRegistry.ParseFloat(args, 0, "temperature"); Set(s);
                return Describe(Current);
            });
            ctx.Command("weather.wind", "weather.wind <m/s> [degrees the wind blows toward, 0 = north, 90 = east]", args =>
            {
                float speed = DebugCommandRegistry.ParseFloat(args, 0, "speed");
                float deg = args.Length > 1 ? DebugCommandRegistry.ParseFloat(args, 1, "direction") : 45f;
                float rad = deg * Mathf.Deg2Rad;
                var s = _state; s.WindMetresPerSecond = new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad)) * speed; Set(s);
                return Describe(Current);
            });
        }

        public static string Describe(WeatherState s) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0}: {1:0.0} °C, humidity {2:0%}, cloud {3:0%}, {4} {5:0%}, wind {6:0.0} m/s, visibility {7:0%}",
                s.Kind, s.AirTemperatureC, s.Humidity01, s.CloudCover01, s.PrecipType, s.Precipitation01, s.WindSpeedMetresPerSecond, s.Visibility01);
    }
}
