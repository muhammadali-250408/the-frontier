namespace Frontier.Contracts
{
    /// <summary>How an <see cref="IStatModifier"/> changes a stat's rate of change.</summary>
    public enum StatModifierType
    {
        /// <summary>
        /// Adds <see cref="IStatModifier.Value"/> units per game hour to the stat's rate.
        /// A campfire warming you: <c>BodyTemperatureC, RateAdd, +1.5</c>. Rain soaking you: <c>Wetness01, RateAdd, +0.4</c>.
        /// </summary>
        RateAdd = 0,

        /// <summary>
        /// Multiplies the stat's base drain/gain rate by <see cref="IStatModifier.Value"/> (1 = no change).
        /// Desert heat: <c>Thirst01, RateMultiply, 2.5</c>. Difficulty "Pilgrim": <c>Hunger01, RateMultiply, 0.5</c>.
        /// Multipliers combine by multiplying; they apply to the base rate before <see cref="RateAdd"/> terms.
        /// </summary>
        RateMultiply = 1,
    }

    /// <summary>
    /// A continuous influence on one stat, added with <see cref="ISurvivalStats.AddModifier"/> and removed with
    /// <see cref="ISurvivalStats.RemoveModifier"/>. Value may change every frame (a fire's warmth falls with distance);
    /// the survival module reads it each simulation tick. Rates are per <b>game</b> hour, so time scale and sleep
    /// skipping work automatically.
    /// The net rate for a stat is: <c>baseRate * product(RateMultiply) + sum(RateAdd)</c>.
    /// </summary>
    public interface IStatModifier
    {
        /// <summary>Kind-prefixed id of what this is, for debugging and UI: <c>"fire.campfire"</c>, <c>"condition.cholera"</c>, <c>"difficulty"</c>.</summary>
        string SourceId { get; }

        StatId Stat { get; }

        StatModifierType Type { get; }

        /// <summary>Units per game hour for <see cref="StatModifierType.RateAdd"/>; a factor for <see cref="StatModifierType.RateMultiply"/>.</summary>
        float Value { get; }
    }

    /// <summary>
    /// Plain fixed-value <see cref="IStatModifier"/> for the common case. Change <see cref="Value"/> to
    /// retune it in place; implement <see cref="IStatModifier"/> yourself for values computed on read.
    /// Removal is by reference, so keep the instance you added.
    /// </summary>
    public sealed class StatModifier : IStatModifier
    {
        public string SourceId { get; }
        public StatId Stat { get; }
        public StatModifierType Type { get; }
        public float Value { get; set; }

        public StatModifier(string sourceId, StatId stat, StatModifierType type, float value)
        {
            SourceId = sourceId;
            Stat = stat;
            Type = type;
            Value = value;
        }

        public override string ToString()
        {
            return $"{SourceId}: {Stat} {Type} {Value}";
        }
    }
}
