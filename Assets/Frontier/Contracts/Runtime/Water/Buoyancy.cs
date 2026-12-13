using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>Physical constants for water, SI units.</summary>
    public static class WaterConstants
    {
        /// <summary>Fresh water density, kg/m³.</summary>
        public const float FreshWaterDensityKgPerM3 = 1000f;

        /// <summary>Sea water density, kg/m³.</summary>
        public const float SaltWaterDensityKgPerM3 = 1025f;

        /// <summary>Standard gravity, m/s². Matches Unity's default Physics.gravity.</summary>
        public const float GravityMetresPerSecondSquared = 9.81f;

        /// <summary>Water at or above this temperature scalds skin, °C.</summary>
        public const float ScaldingTemperatureC = 45f;
    }

    /// <summary>
    /// Buoyancy contract: a floating object (log, carcass, canoe, body, wagon bed) is a set of sphere probes.
    /// For each probe it asks <see cref="IWaterQuery.TryGetSurfaceHeight"/>, then uses these helpers to get the lift,
    /// and drags itself toward <see cref="WaterSample.FlowVelocityMetresPerSecond"/> so it drifts downstream.
    /// The helpers are pure maths so every module floats things the same way.
    /// </summary>
    public static class BuoyancyMath
    {
        /// <summary>
        /// Fraction (0–1) of a sphere of radius <paramref name="radiusM"/> centred at world Y <paramref name="centreHeightM"/>
        /// that lies below a water surface at world Y <paramref name="surfaceHeightM"/>. Exact spherical-cap volume.
        /// </summary>
        public static float SphereSubmergedFraction01(float surfaceHeightM, float centreHeightM, float radiusM)
        {
            if (radiusM <= 0f) return centreHeightM < surfaceHeightM ? 1f : 0f;
            float h = Mathf.Clamp(surfaceHeightM - (centreHeightM - radiusM), 0f, 2f * radiusM);
            return Mathf.Clamp01(h * h * (3f * radiusM - h) / (4f * radiusM * radiusM * radiusM));
        }

        /// <summary>
        /// Upward buoyant force in newtons on a body of <paramref name="volumeM3"/> with <paramref name="submerged01"/> of it
        /// under water of <paramref name="densityKgPerM3"/> (use <see cref="WaterSample.DensityKgPerM3"/>).
        /// Apply as <c>Vector3.up * force</c>.
        /// </summary>
        public static float BuoyantForceNewtons(float volumeM3, float submerged01, float densityKgPerM3 = WaterConstants.FreshWaterDensityKgPerM3)
        {
            return densityKgPerM3 * WaterConstants.GravityMetresPerSecondSquared * Mathf.Max(0f, volumeM3) * Mathf.Clamp01(submerged01);
        }
    }
}
