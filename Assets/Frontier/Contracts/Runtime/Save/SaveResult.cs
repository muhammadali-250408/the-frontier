namespace Frontier.Contracts
{
    /// <summary>Outcome of a save, load or delete. Numbers are stable (logged and shown in bug reports).</summary>
    public enum SaveStatus
    {
        Ok = 0,
        /// <summary>No save exists in that slot.</summary>
        SlotNotFound = 1,
        /// <summary>The file could not be parsed. The slot is left as it was.</summary>
        Corrupt = 2,
        /// <summary>The file was written by a newer build (<see cref="SaveFileData.FormatVersion"/> too high).</summary>
        NewerFormat = 3,
        /// <summary>Reading or writing storage failed (disk full, permissions).</summary>
        StorageError = 4,
        /// <summary>Another save or load is in progress.</summary>
        Busy = 5,
        /// <summary>The slot id was <c>default</c> or otherwise invalid.</summary>
        InvalidSlot = 6,
        /// <summary>A saveable threw while capturing; nothing was written.</summary>
        CaptureFailed = 7,
    }

    /// <summary>Result of an <see cref="ISaveService"/> call.</summary>
    public struct SaveResult
    {
        public SaveStatus Status;
        public SaveSlotId Slot;
        /// <summary>Header of the save written or loaded. Default on failure.</summary>
        public SaveSlotInfo Info;
        /// <summary>Short reason on failure, or a summary of warnings on success. Never null when built with the helpers.</summary>
        public string Message;
        /// <summary>On load: entries in the file with no registered saveable (ignored, so old saves still load).</summary>
        public string[] UnknownKeys;
        /// <summary>On load: registered saveables with no entry in the file (they keep their current state).</summary>
        public string[] MissingKeys;
        /// <summary>On load: saveables that threw in RestoreState or whose state could not be read. Others still restore.</summary>
        public string[] FailedKeys;

        public bool Ok => Status == SaveStatus.Ok;

        public static SaveResult Success(SaveSlotId slot, SaveSlotInfo info, string message = "") =>
            new SaveResult { Status = SaveStatus.Ok, Slot = slot, Info = info, Message = message ?? string.Empty, UnknownKeys = Empty, MissingKeys = Empty, FailedKeys = Empty };

        public static SaveResult Fail(SaveStatus status, SaveSlotId slot, string message) =>
            new SaveResult { Status = status, Slot = slot, Message = message ?? string.Empty, UnknownKeys = Empty, MissingKeys = Empty, FailedKeys = Empty };

        public override string ToString() => Ok ? $"{Slot}: ok {Message}".TrimEnd() : $"{Slot}: {Status} {Message}".TrimEnd();

        private static readonly string[] Empty = new string[0];
    }
}
