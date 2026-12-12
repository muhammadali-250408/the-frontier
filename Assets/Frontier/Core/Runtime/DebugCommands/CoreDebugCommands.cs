using System;
using System.Collections.Generic;
using System.Globalization;

namespace Frontier.Core
{
    /// <summary>Registers the core "time.*" commands against a clock.</summary>
    public static class CoreDebugCommands
    {
        public static IDisposable RegisterClockCommands(IDebugCommands commands, IGameClock clock)
        {
            var handles = new List<IDisposable>
            {
                commands.Register("time", "time - show the in-game date and time", _ =>
                    $"{clock.Now:yyyy-MM-dd HH:mm} ({clock.Season}), scale {clock.TimeScale.ToString(CultureInfo.InvariantCulture)}x{(clock.IsPaused ? ", paused" : "")}"),

                commands.Register("time.set", "time.set HH:MM - jump to a time today (or tomorrow if earlier)", args =>
                {
                    string s = DebugCommandRegistry.Require(args, 0, "time HH:MM");
                    if (!TimeSpan.TryParseExact(s, new[] { @"h\:mm", @"hh\:mm" }, CultureInfo.InvariantCulture, out var tod) || tod.TotalHours >= 24)
                        throw new DebugCommandException($"'{s}' is not a time like 18:30");
                    DateTime target = clock.Now.Date + tod;
                    if (target <= clock.Now) target = target.AddDays(1);
                    clock.SkipTo(target);
                    return $"time is now {clock.Now:yyyy-MM-dd HH:mm}";
                }),

                commands.Register("time.scale", "time.scale <game seconds per real second> - e.g. 60 (default), 600 fast, 1 real time", args =>
                {
                    float v = DebugCommandRegistry.ParseFloat(args, 0, "scale");
                    if (v < 0f) throw new DebugCommandException("scale must be >= 0");
                    clock.TimeScale = v;
                    return $"time scale {v.ToString(CultureInfo.InvariantCulture)}";
                }),

                commands.Register("time.pause", "time.pause - toggle pausing the in-game clock", _ =>
                {
                    clock.IsPaused = !clock.IsPaused;
                    return clock.IsPaused ? "clock paused" : "clock running";
                }),

                commands.Register("time.date", "time.date YYYY-MM-DD - set the date, keeping the time of day", args =>
                {
                    string s = DebugCommandRegistry.Require(args, 0, "date YYYY-MM-DD");
                    if (!DateTime.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                        throw new DebugCommandException($"'{s}' is not a date like 1851-09-14");
                    clock.SetTime(d.Date + clock.Now.TimeOfDay);
                    return $"date is now {clock.Now:yyyy-MM-dd} ({clock.Season})";
                }),
            };
            return new CompositeDisposable(handles);
        }

        private sealed class CompositeDisposable : IDisposable
        {
            private List<IDisposable> _items;
            public CompositeDisposable(List<IDisposable> items) { _items = items; }
            public void Dispose()
            {
                if (_items == null) return;
                foreach (var d in _items) d.Dispose();
                _items = null;
            }
        }
    }
}
