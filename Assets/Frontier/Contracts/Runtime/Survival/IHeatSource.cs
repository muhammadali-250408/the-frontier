using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Something that warms the player when nearby: campfire, stove, forge, hot spring.
    /// Implemented by the owner of the object (camps and fires live in <c>Items/</c>); survival reads it
    /// through <see cref="IHeatSourceRegistry"/> to warm the player and dry clothing.
    /// Warmth falls off with distance and is zero beyond <see cref="RadiusMetres"/>.
    /// </summary>
    public interface IHeatSource
    {
        /// <summary>World position, metres.</summary>
        Vector3 Position { get; }

        /// <summary>Heat output in watts. A small campfire is about 10 000 W; 0 when unlit.</summary>
        float HeatWatts { get; }

        /// <summary>Distance beyond which the source has no effect, metres.</summary>
        float RadiusMetres { get; }
    }

    /// <summary>
    /// Where heat sources announce themselves. A fire registers when lit (or spawned) and unregisters when
    /// destroyed; an unlit fire may stay registered with <see cref="IHeatSource.HeatWatts"/> = 0.
    /// Main thread only. Provided by Survival. Fake: <c>Frontier.Fakes.FakeHeatSourceRegistry</c>.
    /// </summary>
    public interface IHeatSourceRegistry
    {
        void Register(IHeatSource source);

        /// <summary>Returns false if the source was not registered.</summary>
        bool Unregister(IHeatSource source);

        /// <summary>
        /// Sum of the warmth reaching <paramref name="worldPos"/> from all sources, in watts, using linear falloff
        /// to zero at each source's radius. 0 when nothing is in range.
        /// </summary>
        float HeatWattsAt(Vector3 worldPos);
    }
}
