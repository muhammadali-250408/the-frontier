namespace Frontier.Core
{
    /// <summary>
    /// Implemented by anything with state that must survive save and load. Each module saves its own state under
    /// its own key; the save system never knows module internals. Register with <see cref="ISaveRegistry"/>.
    /// </summary>
    public interface ISaveable
    {
        /// <summary>Stable, unique key, lowercase and dotted: "core.clock", "survival.player".</summary>
        string SaveKey { get; }

        /// <summary>Version of the state shape. Bump when the DTO changes and handle old versions in <see cref="RestoreState"/>.</summary>
        int SchemaVersion { get; }

        /// <summary>Return a plain serializable DTO ([Serializable] class with public fields; no UnityEngine.Object references, use definition ids).</summary>
        object CaptureState();

        /// <summary>Apply a DTO produced by <see cref="CaptureState"/> at schema <paramref name="fromVersion"/>.</summary>
        void RestoreState(object state, int fromVersion);
    }
}
