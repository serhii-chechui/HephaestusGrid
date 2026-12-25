using System;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Integer address of a grid cell. The meaning of <see cref="X"/> and <see cref="Y"/> is defined by the
    /// <see cref="IGridLayout"/> that owns the cell (column/row for a square grid, axial q/r for a hex grid, etc.).
    /// </summary>
    [Serializable]
    public readonly struct GridCoord : IEquatable<GridCoord>
    {
        public static readonly GridCoord Zero = new GridCoord(0, 0);

        public readonly int X;
        public readonly int Y;

        public GridCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static GridCoord FromVector2Int(Vector2Int value) => new GridCoord(value.x, value.y);

        /// <summary>The serializable form of the coordinate (Unity can't serialize readonly fields).</summary>
        public Vector2Int ToVector2Int() => new Vector2Int(X, Y);

        public static GridCoord operator +(GridCoord a, GridCoord b) => new GridCoord(a.X + b.X, a.Y + b.Y);

        public static GridCoord operator -(GridCoord a, GridCoord b) => new GridCoord(a.X - b.X, a.Y - b.Y);

        public static bool operator ==(GridCoord a, GridCoord b) => a.X == b.X && a.Y == b.Y;

        public static bool operator !=(GridCoord a, GridCoord b) => !(a == b);

        public bool Equals(GridCoord other) => X == other.X && Y == other.Y;

        public override bool Equals(object obj) => obj is GridCoord other && Equals(other);

        public override int GetHashCode()
        {
            unchecked
            {
                return (X * 73856093) ^ (Y * 19349663);
            }
        }

        public override string ToString() => $"({X}, {Y})";
    }
}
