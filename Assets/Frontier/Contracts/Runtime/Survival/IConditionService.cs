using System;
using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Ids of the illnesses Survival simulates in Phase 1–3, based on what actually killed trail emigrants.
    /// Ids are lowercase and prefixed with <c>condition.</c>. A <c>ConditionDefinition</c> asset will carry the
    /// symptoms and stat modifiers per id once the <c>Data/</c> base types land.
    /// </summary>
    public static class ConditionIds
    {
        public const string Prefix = "condition.";

        /// <summary>From fouled water. Fast, severe thirst; the deadliest trail disease.</summary>
        public const string Cholera = "condition.cholera";

        /// <summary>From bad water or spoiled food. Thirst and hunger drain faster.</summary>
        public const string Dysentery = "condition.dysentery";

        /// <summary>Tick-borne fever of the Rockies (Colorado tick fever / spotted fever). Fatigue and fever.</summary>
        public const string MountainFever = "condition.mountain_fever";

        /// <summary>Weeks without fresh food. Slow fatigue and slower healing.</summary>
        public const string Scurvy = "condition.scurvy";

        /// <summary>Raw, undercooked or spoiled meat. Short and unpleasant.</summary>
        public const string FoodPoisoning = "condition.food_poisoning";

        /// <summary>A cold or chill caught from long wet-and-cold exposure.</summary>
        public const string Chill = "condition.chill";
    }

    /// <summary>Why a condition ended, carried on <see cref="ConditionEnded"/>. Saved by number; do not renumber.</summary>
    public enum ConditionEndReason
    {
        /// <summary>Ran its course.</summary>
        Recovered = 0,
        /// <summary>Removed by a remedy or treatment.</summary>
        Cured = 1,
        /// <summary>Removed by a debug command, load or reset.</summary>
        Cleared = 2,
    }

    /// <summary>Snapshot of one active condition.</summary>
    [Serializable]
    public struct ConditionState
    {
        /// <summary>A <see cref="ConditionIds"/> value.</summary>
        public string ConditionId;

        /// <summary>0–1. 0 = just caught (no symptoms yet), 1 = at its worst.</summary>
        public float Severity01;

        /// <summary>Game hours since it was contracted.</summary>
        public float ElapsedHours;

        /// <summary>True once a treatment has been applied; the real module then slows or reverses progression.</summary>
        public bool IsTreated;

        /// <summary>What caused it: <c>"water.alkali_spring"</c>, <c>"item.raw_venison"</c>. May be null.</summary>
        public string SourceId;
    }

    /// <summary>
    /// Illnesses the player has. Each active condition applies its own <see cref="IStatModifier"/>s to
    /// <see cref="ISurvivalStats"/> (cholera multiplies thirst rate, fever raises body temperature) and
    /// progresses over game time. Disease is a slow, readable story: symptoms come hours after the cause.
    /// Registered as a service. Main thread only. Publishes <see cref="ConditionContracted"/>,
    /// <see cref="ConditionSeverityChanged"/> and <see cref="ConditionEnded"/>.
    /// Fake: <c>Frontier.Fakes.FakeConditionService</c>, no progression unless set by hand.
    /// </summary>
    public interface IConditionService
    {
        /// <summary>Active conditions. The list is owned by the service; do not keep it across frames.</summary>
        IReadOnlyList<ConditionState> Active { get; }

        bool Has(string conditionId);

        bool TryGet(string conditionId, out ConditionState state);

        /// <summary>
        /// Gives the player a condition. Returns true if it is new; false if they already had it (the existing
        /// one is kept; severity is raised to <paramref name="initialSeverity01"/> if higher).
        /// </summary>
        bool Contract(string conditionId, string sourceId, float initialSeverity01 = 0f);

        /// <summary>
        /// Applies a treatment (boiled water and rest, a remedy, laudanum) with an effectiveness of 0–1.
        /// Returns false if the player does not have the condition.
        /// </summary>
        bool Treat(string conditionId, string remedyId, float effectiveness01);

        /// <summary>Removes the condition. Returns false if the player did not have it.</summary>
        bool End(string conditionId, ConditionEndReason reason);
    }
}
