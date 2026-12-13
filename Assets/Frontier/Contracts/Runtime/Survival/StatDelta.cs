using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// A one-off change to a stat: eating, drinking, falling in a river, sleeping off fatigue.
    /// For continuous effects (a fire, rain, clothing, illness) use an <see cref="IStatModifier"/> instead.
    /// Amount is in the stat's own unit (0–1 for needs, °C for body temperature) and is added, then clamped.
    /// Negative is good for needs: eating is <c>new StatDelta(StatId.Hunger01, -0.3f, "item.jerky")</c>.
    /// </summary>
    [Serializable]
    public struct StatDelta
    {
        public StatId Stat;

        /// <summary>Added to the current value, then clamped by <see cref="SurvivalStatLimits.Clamp"/>.</summary>
        public float Amount;

        /// <summary>What caused it, as a kind-prefixed id: <c>"item.jerky"</c>, <c>"water.river"</c>, <c>"debug"</c>. May be null.</summary>
        public string SourceId;

        public StatDelta(StatId stat, float amount, string sourceId = null)
        {
            Stat = stat;
            Amount = amount;
            SourceId = sourceId;
        }

        public override string ToString()
        {
            return $"{Stat} {Amount:+0.###;-0.###} ({SourceId ?? "unknown"})";
        }
    }
}
