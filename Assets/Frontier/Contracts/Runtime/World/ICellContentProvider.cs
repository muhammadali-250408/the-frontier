using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// How other modules attach content to a world cell without editing cell scenes:
    /// vegetation, rocks, animal spawners, settlements, ambience zones.
    /// Register with <see cref="IWorldStreaming.RegisterContentProvider"/>.
    /// <para>
    /// Calls are synchronous on the main thread. Keep <see cref="OnCellLoaded"/> under about 1 ms; queue heavier
    /// work on the tick scheduler and spread it over frames. Parent every spawned object under
    /// <see cref="CellLoadContext.Root"/>: it is moved by floating origin shifts and destroyed on unload.
    /// </para>
    /// </summary>
    public interface ICellContentProvider
    {
        /// <summary>Stable id for logs and debugging, for example <c>"wildlife.spawners"</c>.</summary>
        string ProviderId { get; }

        /// <summary>Lower runs first on load and last on unload. Vegetation uses 100, wildlife 200, audio 300.</summary>
        int Order { get; }

        void OnCellLoaded(in CellLoadContext context);

        /// <summary>Called before the cell root is destroyed. Release anything not parented under the root.</summary>
        void OnCellUnloading(CellCoord cell);
    }

    /// <summary>What a content provider gets when a cell loads.</summary>
    public readonly struct CellLoadContext
    {
        public readonly CellCoord Cell;
        /// <summary>Unity world position of the cell's minimum X/Z corner (Y = 0), under the current origin.</summary>
        public readonly Vector3 MinCorner;
        public readonly float SizeMetres;
        /// <summary>Parent transform for spawned content. May be null in fakes created without cell roots.</summary>
        public readonly Transform Root;
        /// <summary>Deterministic seed for this cell (<see cref="CellCoord.Seed"/> with the world seed).</summary>
        public readonly int Seed;

        public CellLoadContext(CellCoord cell, Vector3 minCorner, float sizeMetres, Transform root, int seed)
        {
            Cell = cell;
            MinCorner = minCorner;
            SizeMetres = sizeMetres;
            Root = root;
            Seed = seed;
        }

        /// <summary>True when a Unity world position's X/Z lies inside this cell.</summary>
        public bool Contains(Vector3 worldPos) =>
            worldPos.x >= MinCorner.x && worldPos.x < MinCorner.x + SizeMetres &&
            worldPos.z >= MinCorner.z && worldPos.z < MinCorner.z + SizeMetres;
    }
}
