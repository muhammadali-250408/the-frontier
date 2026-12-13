using System;
using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Working, unoptimised <see cref="IHeatSourceRegistry"/>: a list and a linear scan with the contract's
    /// linear falloff. Fine for tests and sandbox scenes with a handful of fires.
    /// </summary>
    public sealed class FakeHeatSourceRegistry : IHeatSourceRegistry
    {
        private readonly List<IHeatSource> _sources = new List<IHeatSource>();

        public IReadOnlyList<IHeatSource> Sources => _sources;

        public void Register(IHeatSource source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (!_sources.Contains(source)) _sources.Add(source);
        }

        public bool Unregister(IHeatSource source)
        {
            return _sources.Remove(source);
        }

        public float HeatWattsAt(Vector3 worldPos)
        {
            float total = 0f;
            for (int i = 0; i < _sources.Count; i++)
            {
                var s = _sources[i];
                if (s.RadiusMetres <= 0f || s.HeatWatts <= 0f) continue;
                float d = Vector3.Distance(worldPos, s.Position);
                if (d >= s.RadiusMetres) continue;
                total += s.HeatWatts * (1f - d / s.RadiusMetres);
            }
            return total;
        }
    }

    /// <summary>Settable <see cref="IHeatSource"/> for tests and sandbox scenes.</summary>
    public sealed class FakeHeatSource : IHeatSource
    {
        public Vector3 Position { get; set; }
        public float HeatWatts { get; set; }
        public float RadiusMetres { get; set; }

        public FakeHeatSource(Vector3 position, float heatWatts, float radiusMetres)
        {
            Position = position;
            HeatWatts = heatWatts;
            RadiusMetres = radiusMetres;
        }
    }
}
