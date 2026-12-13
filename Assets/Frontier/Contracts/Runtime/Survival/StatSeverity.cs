namespace Frontier.Contracts
{
    /// <summary>
    /// How bad a stat is, used for HUD warnings, voice lines, movement penalties and health damage.
    /// Ordered, so <c>severity &gt;= StatSeverity.Serious</c> works. Saved by number; do not renumber.
    /// </summary>
    public enum StatSeverity
    {
        /// <summary>Fine. No effect.</summary>
        None = 0,
        /// <summary>Noticeable (hungry, thirsty, tired, damp, chilled or warm). Diegetic cues only.</summary>
        Mild = 1,
        /// <summary>Hurting performance (stamina, aim sway, speed). Player should act soon.</summary>
        Serious = 2,
        /// <summary>Life-threatening. The health module starts applying damage.</summary>
        Critical = 3,
    }

    /// <summary>
    /// Which side of normal a stat is on. Only body temperature has two sides; every other stat is
    /// <see cref="High"/> when it has any severity, because 0 is the good end.
    /// </summary>
    public enum StatDirection
    {
        Normal = 0,
        /// <summary>Below the normal band (only body temperature: hypothermia).</summary>
        Low = 1,
        /// <summary>Above the normal band (hunger, thirst, fatigue, wetness; body temperature: hyperthermia).</summary>
        High = 2,
    }
}
