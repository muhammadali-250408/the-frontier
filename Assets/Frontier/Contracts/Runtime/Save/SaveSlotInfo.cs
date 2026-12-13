using System;

namespace Frontier.Contracts
{
    /// <summary>A save slot as the load and save menus see it. Built from <see cref="SaveHeader"/>.</summary>
    public struct SaveSlotInfo
    {
        public SaveSlotId Slot;
        public string DisplayName;
        /// <summary>Real-world time of the save, UTC.</summary>
        public DateTime SavedAtUtc;
        /// <summary>In-game date and time at save.</summary>
        public DateTime GameTime;
        public int DayIndex;
        public double PlaytimeSeconds;
        /// <summary><see cref="SaveFileData.FormatVersion"/> of the file.</summary>
        public int FormatVersion;
        public string GameVersion;

        public static SaveSlotInfo FromFile(SaveSlotId slot, SaveFileData file)
        {
            var h = file?.Header ?? new SaveHeader();
            return new SaveSlotInfo
            {
                Slot = slot,
                DisplayName = h.DisplayName ?? string.Empty,
                SavedAtUtc = new DateTime(ClampTicks(h.SavedAtUtcTicks), DateTimeKind.Utc),
                GameTime = new DateTime(ClampTicks(h.GameTimeTicks)),
                DayIndex = h.DayIndex,
                PlaytimeSeconds = h.PlaytimeSeconds,
                FormatVersion = file?.FormatVersion ?? 0,
                GameVersion = h.GameVersion ?? string.Empty,
            };
        }

        private static long ClampTicks(long ticks)
        {
            if (ticks < DateTime.MinValue.Ticks) return DateTime.MinValue.Ticks;
            if (ticks > DateTime.MaxValue.Ticks) return DateTime.MaxValue.Ticks;
            return ticks;
        }
    }
}
