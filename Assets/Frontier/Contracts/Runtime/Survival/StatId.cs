namespace Frontier.Contracts
{
    /// <summary>
    /// The survival stats tracked for the player (and later for horses).
    /// Values are saved by number, so never renumber or reuse a value; add new stats at the end.
    /// Health is not a survival stat: it lives in <c>Combat/</c> (<c>IHealth</c>). Survival reports
    /// critical states through <see cref="StatThresholdCrossed"/> and the health module decides the damage.
    /// Disease is not a scalar stat either: see <see cref="IConditionService"/>.
    /// </summary>
    public enum StatId
    {
        /// <summary>0–1. 0 = fully fed, 1 = starving. Drains slowly (days to starvation).</summary>
        Hunger01 = 0,

        /// <summary>0–1. 0 = fully hydrated, 1 = dying of thirst. Drains faster than hunger and scales with heat and exertion.</summary>
        Thirst01 = 1,

        /// <summary>0–1. 0 = well rested, 1 = collapsing. Rises while awake and exerting, falls while sleeping.</summary>
        Fatigue01 = 2,

        /// <summary>0–1. 0 = dry, 1 = soaked through. Rises in rain and water, falls by a fire or in dry air.</summary>
        Wetness01 = 3,

        /// <summary>Core body temperature in °C. Normal is 37. See <see cref="SurvivalStatLimits"/> for the range and bands.</summary>
        BodyTemperatureC = 4,
    }
}
