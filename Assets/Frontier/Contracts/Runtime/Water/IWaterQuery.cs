using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// The one read API for water: rivers, lakes, springs, washes and the coast.
    /// Fording, swimming, buoyancy, drinking, wildlife, audio and rendering all read water through this.
    ///
    /// Provider: Water module (WS3.1 baked river network; later the live shallow-water window around the player,
    /// blended in behind this same interface). Consumers: Player, Survival, Horses, Wildlife, Audio, Weapons (powder).
    ///
    /// Threading: main thread only. Calls are read-only, cheap (target well under 0.01 ms each) and may be made
    /// many times per frame, e.g. several buoyancy probes per floating object.
    /// Positions are Unity world space (Y up, metres). Only XZ selects the water column in Phase 0; Y may later be
    /// used to choose between stacked water (a pool under a waterfall lip), so pass the real position.
    ///
    /// Fake: <c>Frontier.Fakes.FakeWaterQuery</c>, a set of axis-aligned rectangular water bodies with optional
    /// sloping banks, configured from code or tests.
    /// </summary>
    public interface IWaterQuery
    {
        /// <summary>
        /// Samples the water column at <paramref name="worldPos"/>.
        /// Returns false (and a default sample) when there is no water there, including a dry wash.
        /// </summary>
        bool TryGetWater(Vector3 worldPos, out WaterSample sample);

        /// <summary>
        /// Cheap path for buoyancy and the camera waterline: world-space Y of the surface at <paramref name="worldPos"/>, in metres.
        /// Returns false when there is no water there.
        /// </summary>
        bool TryGetSurfaceHeight(Vector3 worldPos, out float surfaceHeightM);

        /// <summary>
        /// Finds the closest water to <paramref name="fromWorldPos"/> (horizontal distance) within <paramref name="maxRadiusM"/>.
        /// For AI going to drink, the player's "find water" hints and desert navigation.
        /// <paramref name="point"/> is a world position on the water surface with depth greater than zero.
        /// When <paramref name="potableOnly"/> is true only <see cref="WaterSample.IsPotable"/> water is considered.
        /// May be slower than the other calls: do not call it every frame.
        /// </summary>
        bool TryFindNearestWater(Vector3 fromWorldPos, float maxRadiusM, bool potableOnly, out Vector3 point, out WaterSample sample);
    }
}
