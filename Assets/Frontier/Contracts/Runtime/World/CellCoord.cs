using System;

namespace Frontier.Contracts
{
    /// <summary>
    /// Integer coordinate of a world streaming cell on the X/Z plane, in absolute world cells
    /// (unaffected by floating origin shifts). Cell (0,0) covers absolute X in [0, size) and Z in [0, size).
    /// See <see cref="WorldGridSpec"/> for the size and for conversions.
    /// </summary>
    [Serializable]
    public readonly struct CellCoord : IEquatable<CellCoord>
    {
        public readonly int X;
        public readonly int Z;

        public CellCoord(int x, int z)
        {
            X = x;
            Z = z;
        }

        public CellCoord Offset(int dx, int dz) => new CellCoord(X + dx, Z + dz);

        /// <summary>Chebyshev distance in cells (rings around a centre cell).</summary>
        public int ChebyshevDistance(CellCoord other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Z - other.Z));

        /// <summary>
        /// Deterministic per-cell seed for procedural placement, the same on every machine and run.
        /// Content providers use it so a cell looks the same each time it streams in.
        /// </summary>
        public int Seed(int worldSeed)
        {
            unchecked
            {
                uint h = (uint)worldSeed * 0x9E3779B1u;
                h ^= (uint)X * 0x85EBCA77u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)Z * 0xC2B2AE3Du;
                h ^= h >> 16;
                h *= 0x7FEB352Du;
                h ^= h >> 15;
                return (int)h;
            }
        }

        public bool Equals(CellCoord other) => X == other.X && Z == other.Z;
        public override bool Equals(object obj) => obj is CellCoord other && Equals(other);
        public override int GetHashCode() => unchecked((X * 73856093) ^ (Z * 19349663));
        public override string ToString() => "(" + X + ", " + Z + ")";

        public static bool operator ==(CellCoord a, CellCoord b) => a.Equals(b);
        public static bool operator !=(CellCoord a, CellCoord b) => !a.Equals(b);
    }
}
