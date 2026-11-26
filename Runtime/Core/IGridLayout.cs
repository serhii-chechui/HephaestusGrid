using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// The geometry of a grid: how cells are addressed, where they are in the grid's local space, what shape they
    /// have and who their neighbours are. Implementations (hex, square, ...) live in separate packages; everything in
    /// this package (map, pathfinding, rendering) works through this interface only.
    /// </summary>
    public interface IGridLayout
    {
        /// <summary>Number of corners of a cell polygon (6 for hexes, 4 for squares).</summary>
        int CornerCount { get; }

        /// <summary>Number of neighbour directions (6 for hexes, 4 or 8 for squares).</summary>
        int DirectionCount { get; }

        /// <summary>Center of the cell in the grid's local space.</summary>
        Vector2 CellToLocal(GridCoord cell);

        /// <summary>The cell that contains a point of the grid's local space. The cell may lie outside a map.</summary>
        GridCoord LocalToCell(Vector2 localPosition);

        /// <summary>
        /// Writes the cell polygon corners, as offsets from the cell center, into <paramref name="corners"/>
        /// (length at least <see cref="CornerCount"/>). The polygon must be convex and its corners listed in a
        /// consistent winding order.
        /// </summary>
        void GetCorners(Vector2[] corners);

        /// <summary>The neighbour of <paramref name="cell"/> in direction <paramref name="direction"/> (0..DirectionCount-1).</summary>
        GridCoord GetNeighbour(GridCoord cell, int direction);

        /// <summary>Number of steps between two cells on an empty grid.</summary>
        int Distance(GridCoord a, GridCoord b);
    }
}
