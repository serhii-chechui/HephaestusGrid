using System;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid.Tests
{
    /// <summary>Minimal 4-connected square layout used to test the layout-independent code.</summary>
    internal sealed class SquareTestLayout : IGridLayout
    {
        private static readonly GridCoord[] Directions =
        {
            new GridCoord(1, 0), new GridCoord(0, 1), new GridCoord(-1, 0), new GridCoord(0, -1)
        };

        public int CornerCount => 4;

        public int DirectionCount => 4;

        public Vector2 CellToLocal(GridCoord cell) => new Vector2(cell.X, cell.Y);

        public GridCoord LocalToCell(Vector2 localPosition) =>
            new GridCoord(Mathf.RoundToInt(localPosition.x), Mathf.RoundToInt(localPosition.y));

        public void GetCorners(Vector2[] corners)
        {
            corners[0] = new Vector2(-0.5f, -0.5f);
            corners[1] = new Vector2(0.5f, -0.5f);
            corners[2] = new Vector2(0.5f, 0.5f);
            corners[3] = new Vector2(-0.5f, 0.5f);
        }

        public GridCoord GetNeighbour(GridCoord cell, int direction) => cell + Directions[direction];

        public int Distance(GridCoord a, GridCoord b) => Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }
}
