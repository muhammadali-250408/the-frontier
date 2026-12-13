using System;
using UnityEngine;

namespace Frontier.Contracts
{
    /// <summary>
    /// The world cell grid: cell size and the playable cell range. Pure data plus conversion helpers.
    /// "Absolute" positions are metres from the world's fixed origin; Unity world positions equal
    /// absolute positions minus the floating origin (<see cref="IWorldStreaming.OriginCell"/> times the cell size).
    /// </summary>
    [Serializable]
    public struct WorldGridSpec
    {
        /// <summary>256 m: one Unity Terrain tile at 257x257 heightmap samples (1 m per sample).</summary>
        public const float DefaultCellSizeMetres = 256f;

        /// <summary>Edge length of a square cell in metres. Must be positive.</summary>
        public float CellSizeMetres;
        /// <summary>Lowest playable cell, inclusive.</summary>
        public CellCoord MinCell;
        /// <summary>Highest playable cell, inclusive.</summary>
        public CellCoord MaxCell;

        public WorldGridSpec(float cellSizeMetres, CellCoord minCell, CellCoord maxCell)
        {
            if (cellSizeMetres <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSizeMetres));
            if (maxCell.X < minCell.X || maxCell.Z < minCell.Z) throw new ArgumentException("maxCell must not be below minCell");
            CellSizeMetres = cellSizeMetres;
            MinCell = minCell;
            MaxCell = maxCell;
        }

        /// <summary>The Phase 2 vertical slice: 4x4 cells of 256 m (about 1 km²) from cell (0,0).</summary>
        public static WorldGridSpec VerticalSlice => new WorldGridSpec(DefaultCellSizeMetres, new CellCoord(0, 0), new CellCoord(3, 3));

        public int CellCountX => MaxCell.X - MinCell.X + 1;
        public int CellCountZ => MaxCell.Z - MinCell.Z + 1;

        public bool Contains(CellCoord cell) =>
            cell.X >= MinCell.X && cell.X <= MaxCell.X && cell.Z >= MinCell.Z && cell.Z <= MaxCell.Z;

        /// <summary>Cell containing an absolute position (Y ignored). Cells are half-open: [min, min + size).</summary>
        public CellCoord CellAtAbsolute(Vector3 absolutePos) => new CellCoord(
            Mathf.FloorToInt(absolutePos.x / CellSizeMetres),
            Mathf.FloorToInt(absolutePos.z / CellSizeMetres));

        /// <summary>Absolute position of the cell's minimum X/Z corner, Y = 0.</summary>
        public Vector3 CellMinAbsolute(CellCoord cell) => new Vector3(cell.X * CellSizeMetres, 0f, cell.Z * CellSizeMetres);

        /// <summary>Absolute position of the cell's centre, Y = 0.</summary>
        public Vector3 CellCentreAbsolute(CellCoord cell) =>
            CellMinAbsolute(cell) + new Vector3(CellSizeMetres * 0.5f, 0f, CellSizeMetres * 0.5f);

        /// <summary>Converts a Unity world position to absolute, given the current floating origin cell.</summary>
        public Vector3 ToAbsolute(Vector3 worldPos, CellCoord originCell) => worldPos + CellMinAbsolute(originCell);

        /// <summary>Converts an absolute position to Unity world space, given the current floating origin cell.</summary>
        public Vector3 ToWorld(Vector3 absolutePos, CellCoord originCell) => absolutePos - CellMinAbsolute(originCell);
    }
}
