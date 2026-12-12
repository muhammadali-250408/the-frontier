using System.Collections.Generic;

namespace Frontier.Core
{
    /// <summary>Where saveables announce themselves. The save system (Save module) enumerates it.</summary>
    public interface ISaveRegistry
    {
        /// <summary>Add <paramref name="saveable"/>. Throws if another saveable already uses the same key.</summary>
        void Register(ISaveable saveable);

        /// <summary>Remove <paramref name="saveable"/>. Returns false if it was not registered.</summary>
        bool Unregister(ISaveable saveable);

        bool TryGet(string saveKey, out ISaveable saveable);

        /// <summary>Registered saveables, ordered by key (deterministic save files).</summary>
        IReadOnlyList<ISaveable> All { get; }
    }
}
