using System;
using System.Collections.Generic;
using Frontier.Contracts;
using Frontier.Core;

namespace Frontier.Fakes
{
    /// <summary>
    /// <see cref="IWorldObjectStateStore"/> in a sorted dictionary, saved as one entry ("save.world_objects").
    /// Real enough to keep: the real Save module may adopt it as is.
    /// </summary>
    public sealed class FakeWorldObjectStateStore : IWorldObjectStateStore, ISaveable
    {
        public const string Key = "save.world_objects";

        private readonly SortedDictionary<WorldObjectId, Record> _records = new SortedDictionary<WorldObjectId, Record>();
        private List<WorldObjectId> _idCache;

        private struct Record
        {
            public bool Removed;
            public string Json;
        }

        public void SetState(WorldObjectId id, string stateJson)
        {
            RequireValid(id);
            _records[id] = new Record { Removed = false, Json = stateJson ?? string.Empty };
            _idCache = null;
        }

        public bool TryGetState(WorldObjectId id, out string stateJson)
        {
            if (_records.TryGetValue(id, out var r) && !r.Removed)
            {
                stateJson = r.Json;
                return true;
            }
            stateJson = null;
            return false;
        }

        public void MarkRemoved(WorldObjectId id)
        {
            RequireValid(id);
            _records[id] = new Record { Removed = true, Json = string.Empty };
            _idCache = null;
        }

        public bool IsRemoved(WorldObjectId id) => _records.TryGetValue(id, out var r) && r.Removed;

        public bool Forget(WorldObjectId id)
        {
            bool removed = _records.Remove(id);
            if (removed) _idCache = null;
            return removed;
        }

        public int Count => _records.Count;

        public IReadOnlyList<WorldObjectId> Ids => _idCache ?? (_idCache = new List<WorldObjectId>(_records.Keys));

        public void Clear()
        {
            _records.Clear();
            _idCache = null;
        }

        // ---- ISaveable ----

        [Serializable]
        public sealed class State
        {
            public List<Entry> Entries = new List<Entry>();
        }

        [Serializable]
        public sealed class Entry
        {
            public string Id;
            public bool Removed;
            public string Json;
        }

        public string SaveKey => Key;
        public int SchemaVersion => 1;

        public object CaptureState()
        {
            var s = new State();
            foreach (var kv in _records)
                s.Entries.Add(new Entry { Id = kv.Key.Value, Removed = kv.Value.Removed, Json = kv.Value.Json });
            return s;
        }

        public void RestoreState(object state, int fromVersion)
        {
            Clear();
            if (!(state is State s) || s.Entries == null) return;
            foreach (var e in s.Entries)
            {
                if (e == null || !WorldObjectId.TryParse(e.Id, out var id))
                {
                    Log.Warn("Save", $"{Key}: skipped bad id '{e?.Id}'");
                    continue;
                }
                _records[id] = new Record { Removed = e.Removed, Json = e.Removed ? string.Empty : (e.Json ?? string.Empty) };
            }
        }

        private static void RequireValid(WorldObjectId id)
        {
            if (!id.IsValid) throw new ArgumentException("World object id is not valid.", nameof(id));
        }
    }
}
