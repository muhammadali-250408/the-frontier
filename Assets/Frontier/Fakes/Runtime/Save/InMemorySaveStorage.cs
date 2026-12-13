using System;
using System.Collections.Generic;
using Frontier.Contracts;

namespace Frontier.Fakes
{
    /// <summary><see cref="ISaveStorage"/> in a dictionary. Default storage of <see cref="FakeSaveService"/>; tests can edit <see cref="Raw"/> to simulate corrupt files.</summary>
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        private readonly SortedDictionary<string, string> _slots = new SortedDictionary<string, string>(StringComparer.Ordinal);

        /// <summary>Slot id to stored text. Writable, for tests.</summary>
        public IDictionary<string, string> Raw => _slots;

        /// <summary>Set to make the next writes throw an IOException (disk full).</summary>
        public bool FailWrites { get; set; }

        public int WriteCount { get; private set; }

        public bool Exists(SaveSlotId slot) => slot.IsValid && _slots.ContainsKey(slot.Value);

        public bool TryRead(SaveSlotId slot, out string text)
        {
            text = null;
            return slot.IsValid && _slots.TryGetValue(slot.Value, out text);
        }

        public void Write(SaveSlotId slot, string text)
        {
            if (FailWrites) throw new System.IO.IOException("Simulated write failure.");
            _slots[slot.Value] = text ?? string.Empty;
            WriteCount++;
        }

        public bool Delete(SaveSlotId slot) => slot.IsValid && _slots.Remove(slot.Value);

        public IReadOnlyList<SaveSlotId> List()
        {
            var list = new List<SaveSlotId>(_slots.Count);
            foreach (var key in _slots.Keys)
                if (SaveSlotId.TryParse(key, out var id)) list.Add(id);
            return list;
        }
    }
}
