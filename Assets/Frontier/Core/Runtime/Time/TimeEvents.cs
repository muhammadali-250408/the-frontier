using System;

namespace Frontier.Core
{
    /// <summary>Published by the game clock each time a new in-game hour begins during normal time flow.</summary>
    public struct HourPassed : IGameEvent
    {
        public DateTime Time;
        public int Hour;
    }

    /// <summary>Published by the game clock at midnight when a new in-game day begins during normal time flow.</summary>
    public struct DayStarted : IGameEvent
    {
        public DateTime Date;
        public int DayIndex;
        public Season Season;
    }

    /// <summary>Published by <see cref="IGameClock.SkipTo"/> (sleep, wait). Systems should simulate the gap in one step.</summary>
    public struct TimeSkipped : IGameEvent
    {
        public DateTime From;
        public DateTime To;
        public TimeSpan Elapsed => To - From;
    }
}
