using System;
using System.Collections.Generic;

namespace Frontier.Core
{
    /// <summary>
    /// Default <see cref="ITickScheduler"/>. Plain C#: the composition root calls <see cref="Update"/>,
    /// <see cref="FixedUpdate"/> and <see cref="RunHourTick"/>. Registering or disposing during a tick is safe
    /// (takes effect next tick). An exception in one callback is logged and does not stop the others.
    /// </summary>
    public sealed class TickScheduler : ITickScheduler
    {
        private sealed class Entry : IDisposable
        {
            public TickScheduler Owner;
            public TickRate Rate;
            public Action<float> Tick;
            public int Order;
            public long Sequence;
            public bool Removed;

            public void Dispose()
            {
                if (Removed) return;
                Removed = true;
                Owner?.MarkDirty(Rate);
            }
        }

        private readonly List<Entry>[] _lists = new List<Entry>[4];
        private readonly Entry[][] _snapshots = new Entry[4][];
        private readonly bool[] _dirty = new bool[4];
        private long _sequence;
        private float _simAccumulator;
        private readonly Action<Exception> _onException;

        public TickScheduler(float simTicksPerSecond = 4f, Action<Exception> onException = null)
        {
            if (simTicksPerSecond <= 0f) throw new ArgumentOutOfRangeException(nameof(simTicksPerSecond));
            SimTicksPerSecond = simTicksPerSecond;
            _onException = onException ?? (e => Log.Exception(e));
            for (int i = 0; i < 4; i++)
            {
                _lists[i] = new List<Entry>();
                _snapshots[i] = Array.Empty<Entry>();
            }
        }

        public float SimTicksPerSecond { get; }

        public IDisposable Register(TickRate rate, Action<float> tick, int order = 0)
        {
            if (tick == null) throw new ArgumentNullException(nameof(tick));
            var e = new Entry { Owner = this, Rate = rate, Tick = tick, Order = order, Sequence = _sequence++ };
            _lists[(int)rate].Add(e);
            MarkDirty(rate);
            return e;
        }

        /// <summary>Number of live registrations at a rate (for tests and the debug console).</summary>
        public int Count(TickRate rate)
        {
            int n = 0;
            foreach (var e in _lists[(int)rate]) if (!e.Removed) n++;
            return n;
        }

        /// <summary>Call once per frame with Time.deltaTime. Runs EveryFrame ticks, then any Sim ticks that are due.</summary>
        public void Update(float deltaSeconds)
        {
            Run(TickRate.EveryFrame, deltaSeconds);
            _simAccumulator += deltaSeconds;
            float step = 1f / SimTicksPerSecond;
            int guard = 0;
            // At most 4 sim ticks per frame so a long hitch can't spiral.
            while (_simAccumulator >= step && guard++ < 4)
            {
                _simAccumulator -= step;
                Run(TickRate.Sim, step);
            }
            if (_simAccumulator > step) _simAccumulator = step;
        }

        /// <summary>Call from FixedUpdate with Time.fixedDeltaTime.</summary>
        public void FixedUpdate(float fixedDeltaSeconds) => Run(TickRate.Fixed, fixedDeltaSeconds);

        /// <summary>Call when an in-game hour passes (the composition root subscribes this to <see cref="HourPassed"/>).</summary>
        public void RunHourTick() => Run(TickRate.Hour, 3600f);

        private void MarkDirty(TickRate rate) => _dirty[(int)rate] = true;

        private void Run(TickRate rate, float delta)
        {
            int i = (int)rate;
            if (_dirty[i]) Rebuild(i);
            var snapshot = _snapshots[i];
            for (int k = 0; k < snapshot.Length; k++)
            {
                var e = snapshot[k];
                if (e.Removed) continue;
                try { e.Tick(delta); }
                catch (Exception ex) { _onException(ex); }
            }
        }

        private void Rebuild(int i)
        {
            var list = _lists[i];
            list.RemoveAll(e => e.Removed);
            list.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : a.Sequence.CompareTo(b.Sequence));
            _snapshots[i] = list.ToArray();
            _dirty[i] = false;
        }
    }
}
