using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Read-only questions about the ground: height, slope, surface and biome at a point.
    /// Provided by the Terrain module; consumed by player, wildlife, horses, audio, survival, placement.
    /// <para>
    /// Positions are Unity world space (Y up, 1 unit = 1 m, current floating origin). Only X and Z are used.
    /// Main thread only. Cheap enough to call many times per frame (budget: about 1 µs per call).
    /// </para>
    /// <para>
    /// Every call answers anywhere inside the world: unloaded cells fall back to coarse whole-world data
    /// (see <see cref="TerrainSample.IsDetailed"/>). Outside the world, height and slope clamp to the
    /// nearest edge, surface is <see cref="SurfaceType.Unknown"/> and biome is <see cref="BiomeId.None"/>.
    /// </para>
    /// Fake: <c>Frontier.Fakes.FakeWorldQuery</c>, a flat or function-defined height field with
    /// rectangle overrides for surface and biome.
    /// </summary>
    public interface IWorldQuery
    {
        WorldGridSpec Grid { get; }

        /// <summary>World-space Y of the terrain surface at the X/Z of <paramref name="worldPos"/>, metres.</summary>
        float HeightAt(Vector3 worldPos);

        /// <summary>Unit surface normal at X/Z.</summary>
        Vector3 NormalAt(Vector3 worldPos);

        /// <summary>Slope from horizontal at X/Z, 0 to 90 degrees.</summary>
        float SlopeDegreesAt(Vector3 worldPos);

        SurfaceType SurfaceAt(Vector3 worldPos);

        BiomeId BiomeAt(Vector3 worldPos);

        /// <summary>All of the above in one call. Returns false (and a default sample) outside the world.</summary>
        bool TrySample(Vector3 worldPos, out TerrainSample sample);

        /// <summary>True when the point lies inside <see cref="Grid"/>'s playable cells.</summary>
        bool IsInsideWorld(Vector3 worldPos);

        /// <summary>True when the cell containing the point is fully loaded (colliders and content present).</summary>
        bool IsCellLoaded(Vector3 worldPos);
    }
}
