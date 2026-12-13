using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>
    /// Saves and loads the whole game into named slots. Captures every <c>Frontier.Core.ISaveable</c> in the
    /// <c>ISaveRegistry</c>, wraps the states in a versioned <see cref="SaveFileData"/>, and hands the JSON to an
    /// <see cref="ISaveStorage"/>.
    /// </summary>
    /// <remarks>
    /// Main thread only. Phase 0 calls are synchronous: capture, serialize and write all happen inside the call.
    /// A later real implementation may move the write to a background thread, but capture and restore stay on the
    /// main thread and the events below keep their order.
    /// <para>Order on save: <see cref="GameSaving"/>, capture all (sorted by key), write, then <see cref="GameSaved"/>.
    /// Order on load: read and validate, <see cref="GameLoading"/>, restore all (sorted by key), then
    /// <see cref="GameLoaded"/>. Any failure publishes <see cref="SaveFailed"/> instead of the final event.</para>
    /// <para>Fake: <c>Frontier.Fakes.FakeSaveService</c>, JSON via JsonUtility, in-memory storage by default or a
    /// folder via <c>DirectorySaveStorage</c>. Debug commands: <c>save [slot]</c>, <c>load [slot]</c>,
    /// <c>save.list</c>, <c>save.delete &lt;slot&gt;</c>.</para>
    /// </remarks>
    public interface ISaveService
    {
        /// <summary>True during a save or load. Calls made then return <see cref="SaveStatus.Busy"/>.</summary>
        bool IsBusy { get; }

        /// <summary>Capture every saveable and write <paramref name="slot"/>, replacing what was there.</summary>
        /// <param name="displayName">Shown in the load menu; null keeps a generated name.</param>
        SaveResult Save(SaveSlotId slot, string displayName = null);

        /// <summary>Read <paramref name="slot"/> and restore every registered saveable that has an entry.</summary>
        SaveResult Load(SaveSlotId slot);

        /// <summary>Delete the slot. Returns <see cref="SaveStatus.SlotNotFound"/> if it was empty.</summary>
        SaveResult Delete(SaveSlotId slot);

        bool Exists(SaveSlotId slot);

        /// <summary>Header of one slot without restoring anything.</summary>
        bool TryGetInfo(SaveSlotId slot, out SaveSlotInfo info);

        /// <summary>Every readable slot, newest save first. Unreadable files are left out.</summary>
        IReadOnlyList<SaveSlotInfo> ListSlots();
    }

    /// <summary>
    /// Where save text lives. Lets the save service run against memory in tests, a folder on desktop, or a
    /// platform API on consoles. Implementations must make <see cref="Write"/> atomic: a crash mid-write leaves
    /// the old save intact.
    /// </summary>
    public interface ISaveStorage
    {
        bool Exists(SaveSlotId slot);
        bool TryRead(SaveSlotId slot, out string text);
        /// <summary>Throws <see cref="System.IO.IOException"/> (or a subclass) on failure.</summary>
        void Write(SaveSlotId slot, string text);
        bool Delete(SaveSlotId slot);
        /// <summary>Every slot that has data, sorted by id.</summary>
        IReadOnlyList<SaveSlotId> List();
    }

    /// <summary>
    /// Optional for an <c>ISaveable</c>: says which DTO type to deserialize for a given schema version. Implement it
    /// when the DTO class was renamed or replaced between versions; otherwise the type name stored in the file is used.
    /// </summary>
    public interface ISaveStateTypeProvider
    {
        /// <summary>DTO type written at <paramref name="schemaVersion"/>. Return null to fall back to the stored name.</summary>
        System.Type GetStateType(int schemaVersion);
    }
}
