using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Evaluates <see cref="AmbienceLayerDefinition.Weight01"/> for the layers it was given, from the clock, weather
    /// and a settable habitat; plays nothing. Re-evaluates on every <see cref="Refresh"/> and
    /// <see cref="GetActiveLayers"/> call. Hush time is <see cref="NowSeconds"/>, which only tests move.
    /// Does not hush itself on loud noises (the real service does).
    /// </summary>
    public sealed class FakeAmbienceService : IAmbienceService
    {
        private readonly List<AmbienceLayerDefinition> _layers = new List<AmbienceLayerDefinition>();
        private readonly IGameClock _clock;
        private readonly IWeatherService _weather;
        private readonly IWorldQuery _world;
        private double _hushEnd = double.MinValue;
        private float _hushLength;
        private float _wildlife = 1f;
        private float _enclosure;

        public FakeAmbienceService(IGameClock clock = null, IWeatherService weather = null, IWorldQuery world = null)
        {
            _clock = clock;
            _weather = weather;
            _world = world;
            Refresh();
        }

        public AmbienceContext Context { get; private set; }

        public BiomeId HabitatOverride { get; set; }

        /// <summary>Where the listener is. Used for the world biome lookup when there is no override.</summary>
        public Vector3 ListenerPosition { get; set; }

        /// <summary>Weather used when no weather service was given.</summary>
        public WeatherState WeatherFallback { get; set; } = WeatherState.MildClear;

        /// <summary>Hour used when no clock was given.</summary>
        public float HourFallback { get; set; } = 12f;

        public Season SeasonFallback { get; set; } = Season.Summer;

        /// <summary>Real seconds, for hush timing. Only tests move it.</summary>
        public double NowSeconds { get; set; }

        public float Enclosure01 { get => _enclosure; set => _enclosure = Mathf.Clamp01(value); }

        public float WildlifeActivity01 { get => _wildlife; set => _wildlife = Mathf.Clamp01(value); }

        public IReadOnlyList<AmbienceLayerDefinition> Layers => _layers;

        public void AddLayer(AmbienceLayerDefinition layer)
        {
            if (layer != null && !_layers.Contains(layer)) _layers.Add(layer);
        }

        public void ClearLayers() => _layers.Clear();

        public void Hush(float seconds)
        {
            if (seconds <= 0f) return;
            double end = NowSeconds + seconds;
            if (end <= _hushEnd) return;
            _hushEnd = end;
            _hushLength = seconds;
        }

        /// <summary>1 while hushed, then a linear recovery over the hush length, then 0.</summary>
        public float CurrentHush01()
        {
            if (NowSeconds < _hushEnd) return 1f;
            if (_hushLength <= 0f) return 0f;
            float t = (float)((NowSeconds - _hushEnd) / _hushLength);
            return Mathf.Clamp01(1f - t);
        }

        public void Refresh()
        {
            BiomeId habitat = !HabitatOverride.IsNone ? HabitatOverride
                : _world != null ? _world.BiomeAt(ListenerPosition) : BiomeId.None;
            WeatherState weather = _weather != null ? _weather.Current : WeatherFallback;
            AmbienceContext ctx = _clock != null
                ? AmbienceContext.FromClock(habitat, _clock, weather, ListenerPosition)
                : AmbienceContext.Create(habitat, HourFallback, SeasonFallback, weather, ListenerPosition);
            ctx.Enclosure01 = _enclosure;
            ctx.WildlifeActivity01 = _wildlife;
            ctx.Hush01 = CurrentHush01();
            Context = ctx;
        }

        public int GetActiveLayers(List<ActiveAmbienceLayer> results)
        {
            results.Clear();
            Refresh();
            var ctx = Context;
            for (int i = 0; i < _layers.Count; i++)
            {
                float w = _layers[i].Weight01(in ctx);
                if (w <= 0f) continue;
                results.Add(new ActiveAmbienceLayer { LayerId = _layers[i].Id, Layer = _layers[i].Layer, Weight01 = w });
            }
            results.Sort((a, b) => b.Weight01.CompareTo(a.Weight01));
            return results.Count;
        }
    }
}
