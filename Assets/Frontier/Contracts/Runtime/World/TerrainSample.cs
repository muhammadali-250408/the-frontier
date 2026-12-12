using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>Everything <see cref="IWorldQuery"/> knows about the ground at one X/Z point.</summary>
    public struct TerrainSample
    {
        /// <summary>Unity world-space Y of the terrain surface, metres.</summary>
        public float HeightMetres;
        /// <summary>Unit surface normal, world space.</summary>
        public Vector3 Normal;
        /// <summary>Angle between the surface and horizontal, 0 (flat) to 90 (vertical), degrees.</summary>
        public float SlopeDegrees;
        public SurfaceType Surface;
        public BiomeId Biome;
        /// <summary>
        /// True when the cell is loaded and the sample comes from full-resolution data.
        /// False when it comes from the coarse whole-world data (height within about 2 m, surface a best guess).
        /// </summary>
        public bool IsDetailed;
    }
}
