using System;
using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>Version numbers and names shared by every writer and reader of save files.</summary>
    public static class SaveFormat
    {
        /// <summary>
        /// Version of the save file envelope (<see cref="SaveFileData"/>), not of module state. Module state has its own
        /// <c>ISaveable.SchemaVersion</c> per entry. Bump this only when the envelope itself changes.
        /// A reader refuses files with a higher version (<see cref="SaveStatus.NewerFormat"/>).
        /// </summary>
        public const int CurrentVersion = 1;

        /// <summary>File extension used by file-backed storage, including the dot.</summary>
        public const string FileExtension = ".json";
    }

    /// <summary>
    /// The whole save file: a header for the load menu plus one entry per <c>ISaveable</c>. Serialized with
    /// <c>JsonUtility</c> as UTF-8 JSON. Entries are sorted by key so identical games write identical files.
    /// </summary>
    [Serializable]
    public sealed class SaveFileData
    {
        public int FormatVersion = SaveFormat.CurrentVersion;
        public SaveHeader Header = new SaveHeader();
        public List<SaveEntryData> Entries = new List<SaveEntryData>();

        /// <summary>The entry for <paramref name="key"/>, or null.</summary>
        public SaveEntryData FindEntry(string key)
        {
            if (Entries == null) return null;
            for (int i = 0; i < Entries.Count; i++)
                if (Entries[i] != null && string.Equals(Entries[i].Key, key, StringComparison.Ordinal)) return Entries[i];
            return null;
        }
    }

    /// <summary>What the load menu shows without reading module state. Plain fields so JsonUtility can write it.</summary>
    [Serializable]
    public sealed class SaveHeader
    {
        public string SlotId = string.Empty;
        /// <summary>Player-facing name ("Oregon Trail, day 14"). May be empty.</summary>
        public string DisplayName = string.Empty;
        /// <summary>Real-world time of the save, <see cref="DateTime.Ticks"/> in UTC.</summary>
        public long SavedAtUtcTicks;
        /// <summary>In-game date and time (<c>IGameClock.Now</c>) as <see cref="DateTime.Ticks"/>. 0 if no clock.</summary>
        public long GameTimeTicks;
        /// <summary><c>IGameClock.DayIndex</c> at save time.</summary>
        public int DayIndex;
        /// <summary>Total real seconds played in this game, across sessions.</summary>
        public double PlaytimeSeconds;
        /// <summary><c>Application.version</c> of the build that wrote the file, for bug reports.</summary>
        public string GameVersion = string.Empty;
    }

    /// <summary>One saveable's state.</summary>
    [Serializable]
    public sealed class SaveEntryData
    {
        /// <summary><c>ISaveable.SaveKey</c>, lowercase dotted ("core.clock").</summary>
        public string Key = string.Empty;
        /// <summary><c>ISaveable.SchemaVersion</c> when written; passed back as <c>fromVersion</c> on restore.</summary>
        public int SchemaVersion;
        /// <summary>
        /// DTO type as "Namespace.Type+Nested, AssemblyName" (no assembly version), used to deserialize
        /// <see cref="Json"/> unless the saveable implements <see cref="ISaveStateTypeProvider"/>.
        /// </summary>
        public string StateType = string.Empty;
        /// <summary>The DTO as JSON (<c>JsonUtility.ToJson</c>). Empty when the saveable captured null.</summary>
        public string Json = string.Empty;
    }
}
