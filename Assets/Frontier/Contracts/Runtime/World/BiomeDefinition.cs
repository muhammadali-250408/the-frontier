using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// Content definition for one biome (Pacific Northwest conifer forest, Sonoran desert, ...).
    /// Phase 0 keeps only what other modules read; vegetation, wildlife and weather tables are added
    /// by their owners as additive fields or as their own definitions that reference the biome id.
    /// </summary>
    [CreateAssetMenu(menuName = "Frontier/World/Biome", fileName = "biome.new")]
    public class BiomeDefinition : Definition
    {
        public override string IdPrefix => "biome";

        [Tooltip("Surface used when no splat layer dominates.")]
        public SurfaceType DefaultSurface = SurfaceType.Dirt;

        [Tooltip("Typical yearly mean air temperature in °C; a hint for weather and survival fakes.")]
        public float MeanAnnualTemperatureC = 10f;

        public BiomeId BiomeId => new BiomeId(Id);
    }
}
