using System;

namespace Frontier.Core
{
    /// <summary>
    /// Default <see cref="IGameClock"/>. Plain C# so it can be unit tested; the composition root calls
    /// <see cref="Advance"/> once per frame with the real (unscaled) delta time.
    /// </summary>
    public sealed class GameClock : IGameClock, ISaveable
    {
        /// <summary>Default start: 14 September 1851, 08:00 (setting year proposed by the research; see docs).</summary>
        public static readonly DateTime DefaultStart = new DateTime(1851, 9, 14, 8, 0, 0);

        /// <summary>Default speed: 60 game seconds per real second, so one game day lasts 24 real minutes.</summary>
        public const float DefaultTimeScale = 60f;

        private readonly IEventBus _events;
        private readonly DateTime _startDate;
        private DateTime _now;
        private float _timeScale = DefaultTimeScale;
        private double _pendingSeconds;

        public GameClock(IEventBus events = null, DateTime? start = null)
        {
            _events = events;
            _now = start ?? DefaultStart;
            _startDate = _now.Date;
        }

        public DateTime Now => _now;

        public float TimeScale
        {
            get => _timeScale;
            set
            {
                if (float.IsNaN(value) || value < 0f) throw new ArgumentOutOfRangeException(nameof(value), "TimeScale must be >= 0");
                _timeScale = value;
            }
        }

        public bool IsPaused { get; set; }

        public float DayFraction01 => (float)(_now.TimeOfDay.TotalSeconds / 86400.0);

        public Season Season => SeasonOf(_now);

        public int DayIndex => (int)(_now.Date - _startDate).TotalDays;

        /// <summary>Advance by <paramref name="realDeltaSeconds"/> of real time. Publishes hour and day events crossed.</summary>
        public void Advance(float realDeltaSeconds)
        {
            if (IsPaused || realDeltaSeconds <= 0f || _timeScale <= 0f) return;
            _pendingSeconds += (double)realDeltaSeconds * _timeScale;
            // DateTime has 100 ns resolution; keep the remainder so slow scales still advance.
            long ticks = (long)(_pendingSeconds * TimeSpan.TicksPerSecond);
            if (ticks <= 0) return;
            _pendingSeconds -= (double)ticks / TimeSpan.TicksPerSecond;

            DateTime from = _now;
            DateTime to = _now.AddTicks(ticks);
            _now = to;

            // Publish each hour boundary crossed, in order (a big hitch can cross several).
            DateTime nextHour = new DateTime(from.Year, from.Month, from.Day, from.Hour, 0, 0).AddHours(1);
            int guard = 0;
            while (nextHour <= to && guard++ < 48)
            {
                if (nextHour.Hour == 0)
                {
                    _events?.Publish(new DayStarted { Date = nextHour.Date, DayIndex = (int)(nextHour.Date - _startDate).TotalDays, Season = SeasonOf(nextHour) });
                }
                _events?.Publish(new HourPassed { Time = nextHour, Hour = nextHour.Hour });
                nextHour = nextHour.AddHours(1);
            }
        }

        public void SkipTo(DateTime target)
        {
            if (target <= _now) return;
            DateTime from = _now;
            _now = target;
            _pendingSeconds = 0;
            _events?.Publish(new TimeSkipped { From = from, To = target });
        }

        public void SetTime(DateTime time)
        {
            _now = time;
            _pendingSeconds = 0;
        }

        public static Season SeasonOf(DateTime t)
        {
            switch (t.Month)
            {
                case 3: case 4: case 5: return Season.Spring;
                case 6: case 7: case 8: return Season.Summer;
                case 9: case 10: case 11: return Season.Autumn;
                default: return Season.Winter;
            }
        }

        // --- ISaveable ---
        [Serializable]
        public sealed class State
        {
            public long NowTicks;
            public float TimeScale;
        }

        public string SaveKey => "core.clock";
        public int SchemaVersion => 1;
        public object CaptureState() => new State { NowTicks = _now.Ticks, TimeScale = _timeScale };

        public void RestoreState(object state, int fromVersion)
        {
            if (state is State s)
            {
                _now = new DateTime(s.NowTicks);
                _timeScale = s.TimeScale;
                _pendingSeconds = 0;
            }
        }
    }
}
