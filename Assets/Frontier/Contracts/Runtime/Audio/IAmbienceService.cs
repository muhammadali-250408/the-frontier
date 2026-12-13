using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Procedural ambience built from <see cref="AmbienceLayerDefinition"/> data: habitat from World, time and season
    /// from the clock, weather from <see cref="IWeatherService"/>, liveliness from wildlife. Owned by the Audio module;
    /// <c>FakeAmbienceService</c> evaluates layer weights the same way but plays nothing.
    /// <para>Main thread only. The real service re-evaluates a few times per second and cross-fades layers over
    /// seconds, so callers never need to poll it. It hushes biophony by itself when a noise of 120 dB or more
    /// (at 1 m) is emitted within a few hundred metres of the listener.</para>
    /// </summary>
    public interface IAmbienceService
    {
        /// <summary>The context used by the last evaluation.</summary>
        AmbienceContext Context { get; }

        /// <summary>
        /// Habitat override for debug and authored places (a cave, a mine). <see cref="BiomeId.None"/> = use the
        /// biome under the listener from <see cref="IWorldQuery"/>.
        /// </summary>
        BiomeId HabitatOverride { get; set; }

        /// <summary>0 outdoors .. 1 inside a closed building. Set by whoever owns interiors (player or settlements).</summary>
        float Enclosure01 { get; set; }

        /// <summary>1 normal .. 0 lifeless. Set by the wildlife module from local population, at its own rate.</summary>
        float WildlifeActivity01 { get; set; }

        /// <summary>
        /// Silence the animals for <paramref name="seconds"/> (real seconds), then let them recover over about the same
        /// time again. Overlapping calls keep the longest. Use for threats that make no noise (a stalking cougar).
        /// </summary>
        void Hush(float seconds);

        /// <summary>Re-evaluate now instead of at the next update (after teleporting, loading or a debug command).</summary>
        void Refresh();

        /// <summary>Clears <paramref name="results"/> and adds every layer with weight above 0, loudest first. Returns the count.</summary>
        int GetActiveLayers(List<ActiveAmbienceLayer> results);
    }
}
