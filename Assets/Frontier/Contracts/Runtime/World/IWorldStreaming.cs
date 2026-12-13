using System.Collections.Generic;
using UnityEngine;

namespace Frontier.Contracts
{
    public enum CellState : byte
    {
        Unloaded = 0,
        Loading = 1,
        Loaded = 2,
        Unloading = 3,
    }

    /// <summary>
    /// Something the world must be loaded around: the player, a mounted horse, a cutscene camera.
    /// The streamer reads <see cref="Position"/> once per streaming update.
    /// </summary>
    public interface IStreamingSource
    {
        /// <summary>Unity world-space position.</summary>
        Vector3 Position { get; }
        /// <summary>Cells whose square overlaps this radius (metres, X/Z) are kept loaded.</summary>
        float LoadRadiusMetres { get; }
    }

    /// <summary>
    /// Loads and unloads world cells around streaming sources and owns the floating origin.
    /// Provided by the Terrain module (additive cell scenes via Addressables).
    /// <para>
    /// Lifecycle of a cell: Unloaded → Loading → Loaded → Unloading → Unloaded.
    /// On load, every registered <see cref="ICellContentProvider"/> gets <c>OnCellLoaded</c> (ascending
    /// <see cref="ICellContentProvider.Order"/>), then <see cref="CellLoaded"/> is published on the event bus.
    /// On unload, providers get <c>OnCellUnloading</c> (descending order) while the cell root still exists,
    /// then the root is destroyed and <see cref="CellUnloaded"/> is published.
    /// </para>
    /// <para>
    /// Floating origin: to keep float precision, the streamer shifts the world by whole cells when a source
    /// strays far from the origin. It moves every root transform itself and publishes
    /// <see cref="WorldOriginShifted"/>; anything that caches world positions outside the scene hierarchy
    /// must add the event's delta.
    /// </para>
    /// Main thread only. Fake: <c>Frontier.Fakes.FakeWorldStreaming</c>, which loads instantly on demand.
    /// </summary>
    public interface IWorldStreaming
    {
        WorldGridSpec Grid { get; }

        /// <summary>The absolute cell whose minimum corner is currently at Unity world (0, 0, 0).</summary>
        CellCoord OriginCell { get; }

        /// <summary>Absolute cell containing a Unity world position.</summary>
        CellCoord CellAt(Vector3 worldPos);

        /// <summary>Unity world position of the cell's minimum X/Z corner (Y = 0) under the current origin.</summary>
        Vector3 CellMinCorner(CellCoord cell);

        CellState GetState(CellCoord cell);

        bool IsLoaded(CellCoord cell);

        int LoadedCellCount { get; }

        /// <summary>Clears <paramref name="results"/> and fills it with every loaded cell, in no particular order.</summary>
        void GetLoadedCells(List<CellCoord> results);

        void AddSource(IStreamingSource source);

        bool RemoveSource(IStreamingSource source);

        /// <summary>
        /// Registers a content provider. Cells already loaded get <c>OnCellLoaded</c> immediately,
        /// so registration order relative to streaming does not matter.
        /// </summary>
        void RegisterContentProvider(ICellContentProvider provider);

        /// <summary>Unregisters; already-loaded cells get <c>OnCellUnloading</c> so the provider can clean up.</summary>
        bool UnregisterContentProvider(ICellContentProvider provider);
    }
}
