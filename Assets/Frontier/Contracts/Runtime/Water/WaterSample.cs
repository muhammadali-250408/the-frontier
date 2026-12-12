using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// One reading of the water column at a world position, returned by <see cref="IWaterQuery"/>.
    /// Plain data: copy it freely. Heights are world-space Y in metres.
    /// </summary>
    public struct WaterSample
    {
        /// <summary>World-space Y of the water surface at the sampled XZ, in metres.</summary>
        public float SurfaceHeightM;

        /// <summary>World-space Y of the river or lake bed under the sampled XZ, in metres. Always at or below <see cref="SurfaceHeightM"/>.</summary>
        public float BedHeightM;

        /// <summary>Current velocity in world space, metres per second. Mostly horizontal; Y is non-zero on falls and rapids. Zero for still water.</summary>
        public Vector3 FlowVelocityMetresPerSecond;

        /// <summary>Water temperature in °C. PNW snowmelt rivers are ~4–10 °C; hot springs can exceed 60 °C.</summary>
        public float TemperatureC;

        /// <summary>How cloudy the water is, 0 = clear, 1 = opaque (flood, glacial flour). Used by rendering and for "reading" a crossing.</summary>
        public float Turbidity01;

        /// <summary>Whitewater and foam at this point, 0 = smooth, 1 = rapids. Hints at rocks and danger; used by audio and rendering.</summary>
        public float Whitewater01;

        /// <summary>The kind of water body.</summary>
        public WaterBodyType BodyType;

        /// <summary>Drinkability class of the untreated water.</summary>
        public WaterQuality Quality;

        /// <summary>Severity of illness risk from drinking this water untreated, 0 = none, 1 = near-certain. Survival owns how this is applied.</summary>
        public float IllnessRisk01;

        /// <summary>
        /// Stable id of the water body, lowercase and kind-prefixed (<c>water.green-river</c>), or null for unnamed water.
        /// Lets save, maps and quests refer to a river without positions.
        /// </summary>
        public string WaterBodyId;

        /// <summary>Water depth in metres at the sampled XZ (surface minus bed, never negative).</summary>
        public float DepthM => Mathf.Max(0f, SurfaceHeightM - BedHeightM);

        /// <summary>Magnitude of <see cref="FlowVelocityMetresPerSecond"/>, metres per second.</summary>
        public float FlowSpeedMetresPerSecond => FlowVelocityMetresPerSecond.magnitude;

        /// <summary>True when the water is safe to drink untreated (<see cref="WaterQuality.Clean"/> or <see cref="WaterQuality.Silty"/>) and not scalding.</summary>
        public bool IsPotable => (Quality == WaterQuality.Clean || Quality == WaterQuality.Silty) && !IsScalding;

        /// <summary>True when the water would scald on contact (at or above <see cref="WaterConstants.ScaldingTemperatureC"/>).</summary>
        public bool IsScalding => TemperatureC >= WaterConstants.ScaldingTemperatureC;

        /// <summary>Density in kg/m³: salt water for <see cref="WaterBodyType.Ocean"/> or <see cref="WaterQuality.Saline"/>, otherwise fresh.</summary>
        public float DensityKgPerM3 =>
            BodyType == WaterBodyType.Ocean || Quality == WaterQuality.Saline
                ? WaterConstants.SaltWaterDensityKgPerM3
                : WaterConstants.FreshWaterDensityKgPerM3;
    }
}
