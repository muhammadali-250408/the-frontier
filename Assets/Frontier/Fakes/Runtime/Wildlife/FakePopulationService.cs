using System;
using System.Collections.Generic;
using Frontier.Contracts;
using UnityEngine;

namespace Frontier.Fakes
{
    /// <summary>
    /// Dictionary-backed <see cref="IPopulationService"/>. No births, deaths or predator–prey dynamics: counts change
    /// only through <see cref="AddCount"/>. <see cref="Changed"/> carries what the real service publishes as
    /// <see cref="PopulationChanged"/>.
    /// </summary>
    public sealed class FakePopulationService : IPopulationService
    {
        private readonly Dictionary<Vector2Int, Dictionary<string, int>> cells =
            new Dictionary<Vector2Int, Dictionary<string, int>>();

        public event Action<PopulationChanged> Changed;

        public int GetCount(Vector2Int cell, string speciesId)
        {
            return cells.TryGetValue(cell, out var species) && species.TryGetValue(speciesId, out int n) ? n : 0;
        }

        public int AddCount(Vector2Int cell, string speciesId, int delta)
        {
            if (string.IsNullOrEmpty(speciesId)) throw new ArgumentException("Species id is required.", nameof(speciesId));
            if (!cells.TryGetValue(cell, out var species))
            {
                species = new Dictionary<string, int>(StringComparer.Ordinal);
                cells.Add(cell, species);
            }
            species.TryGetValue(speciesId, out int old);
            int now = Mathf.Max(0, old + delta);
            if (now == 0) species.Remove(speciesId); else species[speciesId] = now;
            if (now != old)
                Changed?.Invoke(new PopulationChanged { Cell = cell, SpeciesId = speciesId, OldCount = old, NewCount = now });
            return now;
        }

        /// <summary>Results are sorted by species id so tests are deterministic.</summary>
        public void GetCell(Vector2Int cell, List<SpeciesCount> results)
        {
            results.Clear();
            if (!cells.TryGetValue(cell, out var species)) return;
            foreach (var kv in species) results.Add(new SpeciesCount(kv.Key, kv.Value));
            results.Sort((a, b) => string.CompareOrdinal(a.SpeciesId, b.SpeciesId));
        }
    }
}
