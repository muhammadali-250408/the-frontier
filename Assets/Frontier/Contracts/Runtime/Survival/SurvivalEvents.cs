using Frontier.Core;

namespace Frontier.Contracts
{
    /// <summary>
    /// A survival stat moved into a different <see cref="StatSeverity"/> band, in either direction.
    /// Published by Survival on the event bus. Consumers: HUD (warnings), audio and voice (shivering, panting),
    /// player (movement penalties), health (starts or stops damage at <see cref="StatSeverity.Critical"/>).
    /// </summary>
    public struct StatThresholdCrossed : IGameEvent
    {
        public StatId Stat;
        public StatSeverity Previous;
        public StatSeverity Current;

        /// <summary>Low or High for body temperature; High for the other stats; Normal when <see cref="Current"/> is None.</summary>
        public StatDirection Direction;

        /// <summary>The stat's value right after the crossing.</summary>
        public float Value;

        /// <summary>True when things got worse (<see cref="Current"/> &gt; <see cref="Previous"/>).</summary>
        public bool IsWorsening => Current > Previous;
    }

    /// <summary>The player caught a condition. Published by Survival.</summary>
    public struct ConditionContracted : IGameEvent
    {
        public string ConditionId;
        public string SourceId;
    }

    /// <summary>
    /// A condition's severity crossed a quarter step (0.25, 0.5, 0.75, 1.0) up or down; used for symptom
    /// barks, journal entries and the HUD. Not published for every small change.
    /// </summary>
    public struct ConditionSeverityChanged : IGameEvent
    {
        public string ConditionId;
        public float PreviousSeverity01;
        public float Severity01;
    }

    /// <summary>A condition went away. Published by Survival.</summary>
    public struct ConditionEnded : IGameEvent
    {
        public string ConditionId;
        public ConditionEndReason Reason;
    }
}
