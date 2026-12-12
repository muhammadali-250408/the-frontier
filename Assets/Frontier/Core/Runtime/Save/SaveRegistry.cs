using System;
using System.Collections.Generic;

namespace Frontier.Core
{
    /// <summary>Default <see cref="ISaveRegistry"/>.</summary>
    public sealed class SaveRegistry : ISaveRegistry
    {
        private readonly SortedDictionary<string, ISaveable> _byKey = new SortedDictionary<string, ISaveable>(StringComparer.Ordinal);
        private List<ISaveable> _cache;

        public void Register(ISaveable saveable)
        {
            if (saveable == null) throw new ArgumentNullException(nameof(saveable));
            string key = saveable.SaveKey;
            if (string.IsNullOrEmpty(key)) throw new ArgumentException("SaveKey must not be empty", nameof(saveable));
            if (_byKey.TryGetValue(key, out var existing))
            {
                if (ReferenceEquals(existing, saveable)) return;
                throw new InvalidOperationException($"Save key '{key}' is already registered by {existing.GetType().Name}.");
            }
            _byKey.Add(key, saveable);
            _cache = null;
        }

        public bool Unregister(ISaveable saveable)
        {
            if (saveable == null) return false;
            if (_byKey.TryGetValue(saveable.SaveKey, out var existing) && ReferenceEquals(existing, saveable))
            {
                _byKey.Remove(saveable.SaveKey);
                _cache = null;
                return true;
            }
            return false;
        }

        public bool TryGet(string saveKey, out ISaveable saveable) => _byKey.TryGetValue(saveKey ?? string.Empty, out saveable);

        public IReadOnlyList<ISaveable> All => _cache ?? (_cache = new List<ISaveable>(_byKey.Values));
    }
}
