using System;
using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// The music request rule shared by the real and fake <see cref="IMusicService"/>: highest priority wins, the most
    /// recent request wins a tie, no requests = <see cref="MusicState.Silence"/>. Plain C#, no Unity calls.
    /// </summary>
    public sealed class MusicArbiter
    {
        public struct Entry
        {
            public int Id;
            public MusicState State;
            public int Priority;
            public string Reason;
        }

        private readonly List<Entry> _entries = new List<Entry>();
        private int _nextId = 1;

        /// <summary>Called with (from, to, reason) whenever <see cref="State"/> changes.</summary>
        public event Action<MusicState, MusicState, string> Changed;

        public MusicState State { get; private set; } = MusicState.Silence;

        /// <summary>Active requests, oldest first.</summary>
        public IReadOnlyList<Entry> Entries => _entries;

        public IDisposable Add(MusicState state, int priority, string reason)
        {
            var e = new Entry { Id = _nextId++, State = state, Priority = priority, Reason = reason ?? string.Empty };
            _entries.Add(e);
            Recompute(e.Reason);
            return new Handle(this, e.Id);
        }

        public void Clear()
        {
            _entries.Clear();
            Recompute("cleared");
        }

        private void Remove(int id)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Id != id) continue;
                string reason = _entries[i].Reason;
                _entries.RemoveAt(i);
                Recompute("released " + reason);
                return;
            }
        }

        private void Recompute(string reason)
        {
            MusicState next = MusicState.Silence;
            int best = int.MinValue;
            string winner = reason;
            // Later entries win ties, so iterate oldest first and accept >=.
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].Priority < best) continue;
                best = _entries[i].Priority;
                next = _entries[i].State;
                winner = _entries[i].Reason;
            }
            if (next == State) return;
            var from = State;
            State = next;
            Changed?.Invoke(from, next, _entries.Count == 0 ? reason : winner);
        }

        private sealed class Handle : IDisposable
        {
            private MusicArbiter _owner;
            private readonly int _id;

            public Handle(MusicArbiter owner, int id) { _owner = owner; _id = id; }

            public void Dispose()
            {
                var o = _owner;
                _owner = null;
                o?.Remove(_id);
            }
        }
    }
}
