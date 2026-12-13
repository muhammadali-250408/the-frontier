using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Off-screen population model: how many of each species live in each world cell. Agents are spawned from these
    /// counts when a cell becomes active and folded back into them when it unloads, so hunting out elk in one valley
    /// stays true after you leave. Births, deaths and predator–prey balance run at HourTick.
    /// Cells are the World domain's <see cref="CellCoord"/>.
    /// <para>Main thread only. Publishes <see cref="PopulationChanged"/>. Fake: <c>FakePopulationService</c>, a dictionary.</para>
    /// </summary>
    public interface IPopulationService
    {
        int GetCount(CellCoord cell, string speciesId);

        /// <summary>Adds <paramref name="delta"/> (may be negative). Counts never go below 0. Returns the new count.</summary>
        int AddCount(CellCoord cell, string speciesId, int delta);

        /// <summary>Clears <paramref name="results"/> and fills it with every species with a non-zero count in the cell.</summary>
        void GetCell(CellCoord cell, List<SpeciesCount> results);
    }

    public struct SpeciesCount
    {
        public string SpeciesId;
        public int Count;

        public SpeciesCount(string speciesId, int count)
        {
            SpeciesId = speciesId;
            Count = count;
        }
    }
}
