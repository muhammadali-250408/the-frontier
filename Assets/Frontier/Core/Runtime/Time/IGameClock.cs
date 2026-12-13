using System;

namespace Frontier.Core
{
    /// <summary>
    /// The one in-game clock. Weather, survival, wildlife, NPC schedules and lighting all read it,
    /// so they always agree on the time. Registered as a service; fetch it once and cache it.
    /// </summary>
    /// <remarks>
    /// Units: <see cref="TimeScale"/> is game seconds per real second (60 = one game minute per real second).
    /// Publishes <see cref="HourPassed"/>, <see cref="DayStarted"/> (at midnight) and <see cref="TimeSkipped"/>.
    /// </remarks>
    public interface IGameClock
    {
        /// <summary>Current in-game date and time, for example 1851-09-14 06:30.</summary>
        DateTime Now { get; }

        /// <summary>Game seconds that pass per real second. 0 is allowed (frozen); negative is not.</summary>
        float TimeScale { get; set; }

        /// <summary>True while time is paused (menus, cutscenes). Paused time does not advance.</summary>
        bool IsPaused { get; set; }

        /// <summary>Fraction of the day: 0 = midnight, 0.25 = 06:00, 0.5 = noon.</summary>
        float DayFraction01 { get; }

        /// <summary>Season of <see cref="Now"/>.</summary>
        Season Season { get; }

        /// <summary>Whole days since the clock's start date (day 0 is the start day).</summary>
        int DayIndex { get; }

        /// <summary>
        /// Jump forward to <paramref name="target"/> (sleeping, waiting). Publishes one <see cref="TimeSkipped"/>
        /// event and does NOT publish the HourPassed/DayStarted events in between; systems catch up from the skip.
        /// Targets in the past are ignored.
        /// </summary>
        void SkipTo(DateTime target);

        /// <summary>Set the time directly (debug, loading a save). Publishes nothing.</summary>
        void SetTime(DateTime time);
    }
}
