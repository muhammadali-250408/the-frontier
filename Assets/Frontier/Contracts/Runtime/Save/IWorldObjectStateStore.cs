using System.Collections.Generic;

namespace Frontier.Contracts
{
    /// <summary>Anything in the world whose state outlives its GameObject. The id must not change after creation.</summary>
    public interface IPersistentWorldObject
    {
        WorldObjectId PersistentId { get; }
    }

    /// <summary>
    /// Saved state of world objects, keyed by <see cref="WorldObjectId"/>, independent of what is streamed in. When
    /// a cell unloads, its objects write their state here; when it loads, the content provider reads it back and
    /// skips objects marked removed (a felled tree stays felled). The store itself is one saveable
    /// ("save.world_objects"), so modules never write their own per-object save entries.
    /// </summary>
    /// <remarks>
    /// State is a JSON string the owning module writes and reads (<c>JsonUtility.ToJson</c> of its own DTO), so the
    /// store never knows module types. Keep it small: only what differs from the generated default.
    /// Main thread only. Fake: <c>Frontier.Fakes.FakeWorldObjectStateStore</c>.
    /// </remarks>
    public interface IWorldObjectStateStore
    {
        /// <summary>Store or replace the state of <paramref name="id"/>. Clears a removed mark.</summary>
        void SetState(WorldObjectId id, string stateJson);

        /// <summary>False if nothing is stored or the object is marked removed.</summary>
        bool TryGetState(WorldObjectId id, out string stateJson);

        /// <summary>Mark the object as gone for good (harvested, eaten, destroyed). Drops any stored state.</summary>
        void MarkRemoved(WorldObjectId id);

        bool IsRemoved(WorldObjectId id);

        /// <summary>Forget everything about <paramref name="id"/> (back to the generated default). False if nothing was stored.</summary>
        bool Forget(WorldObjectId id);

        /// <summary>Number of ids with state or a removed mark.</summary>
        int Count { get; }

        /// <summary>Every id with state or a removed mark, sorted.</summary>
        IReadOnlyList<WorldObjectId> Ids { get; }
    }
}
