namespace Frontier.Contracts
{
    /// <summary>Published just before capture. Flush pending state (finish a crafting tick, write positions) here.</summary>
    public struct GameSaving : Frontier.Core.IGameEvent
    {
        public SaveSlotId Slot;
    }

    /// <summary>Published after the file was written (HUD "Game saved" toast).</summary>
    public struct GameSaved : Frontier.Core.IGameEvent
    {
        public SaveSlotId Slot;
        public SaveSlotInfo Info;
    }

    /// <summary>Published after the file was read and validated, before any saveable is restored. Stop simulation and clear transient state here.</summary>
    public struct GameLoading : Frontier.Core.IGameEvent
    {
        public SaveSlotId Slot;
        public SaveSlotInfo Info;
    }

    /// <summary>Published after every saveable was restored. Rebuild caches and views from restored state here.</summary>
    public struct GameLoaded : Frontier.Core.IGameEvent
    {
        public SaveSlotId Slot;
        public SaveSlotInfo Info;
        /// <summary>Saveables that failed to restore (see <see cref="SaveResult.FailedKeys"/>). Usually 0.</summary>
        public int FailedCount;
    }

    /// <summary>Published when a save or load fails before completing.</summary>
    public struct SaveFailed : Frontier.Core.IGameEvent
    {
        public SaveSlotId Slot;
        /// <summary>True if it was a load, false if a save.</summary>
        public bool WasLoad;
        public SaveStatus Status;
        public string Message;
    }
}
