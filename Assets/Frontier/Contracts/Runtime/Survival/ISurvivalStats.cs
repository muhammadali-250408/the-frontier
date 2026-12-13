namespace Frontier.Contracts
{
    /// <summary>
    /// The player's survival stats: hunger, thirst, fatigue, wetness and body temperature.
    /// Registered as a service (<c>Services.Get&lt;ISurvivalStats&gt;()</c>). Main thread only.
    /// <para>
    /// The real module simulates on the 4 Hz sim tick using game time from <c>IGameClock</c>, reads weather,
    /// heat sources and thermal protection, and publishes <see cref="StatThresholdCrossed"/> on the event bus
    /// whenever a stat's <see cref="StatSeverity"/> changes. It does not publish per-frame change events:
    /// pull values with <see cref="Get"/>.
    /// </para>
    /// <para>Fake: <c>Frontier.Fakes.FakeSurvivalStats</c>, values set directly, simulation advanced by hand.</para>
    /// </summary>
    public interface ISurvivalStats
    {
        /// <summary>Current value, in the stat's unit (see <see cref="StatId"/>). Always within <see cref="SurvivalStatLimits"/>.</summary>
        float Get(StatId stat);

        /// <summary>Current severity band of the stat.</summary>
        StatSeverity GetSeverity(StatId stat);

        /// <summary>
        /// Current net rate of change in units per game hour, including every modifier.
        /// The HUD uses its sign for trend arrows; AI barks can use it ("I'm getting cold").
        /// </summary>
        float GetRatePerHour(StatId stat);

        /// <summary>Applies a one-off change, clamps, and publishes <see cref="StatThresholdCrossed"/> if the band changed.</summary>
        void Apply(StatDelta delta);

        /// <summary>Adds a continuous modifier. Adding the same instance twice has no effect.</summary>
        void AddModifier(IStatModifier modifier);

        /// <summary>Removes a modifier by reference. Returns false if it was not present.</summary>
        bool RemoveModifier(IStatModifier modifier);
    }
}
