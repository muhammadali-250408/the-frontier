using Frontier.Core;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>Published after a cell finished loading and every content provider ran.</summary>
    public struct CellLoaded : IGameEvent
    {
        public CellCoord Cell;
    }

    /// <summary>Published after a cell's root was destroyed.</summary>
    public struct CellUnloaded : IGameEvent
    {
        public CellCoord Cell;
    }

    /// <summary>
    /// Published after the floating origin moved. Cell roots are already moved.
    /// Add <see cref="DeltaMetres"/> to any Unity world position you cached outside the scene hierarchy.
    /// </summary>
    public struct WorldOriginShifted : IGameEvent
    {
        public CellCoord OldOriginCell;
        public CellCoord NewOriginCell;
        /// <summary>Offset added to every Unity world position (old origin minus new origin, in metres).</summary>
        public Vector3 DeltaMetres;
    }
}
