using System;
using System.Collections.Generic;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// A finite set of cells on a <see cref="IGridLayout"/> with per-cell walkability. Cells are stored densely and
    /// addressed either by <see cref="GridCoord"/> or by a stable index (0..CellCount-1), which GPU buffers and the
    /// pathfinder use.
    /// </summary>
    public sealed class GridMap
    {
        private readonly GridCoord[] _cells;
        private readonly Dictionary<GridCoord, int> _indices;
        private readonly bool[] _blocked;

        public GridMap(IGridLayout layout, IEnumerable<GridCoord> cells)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            if (cells == null)
            {
                throw new ArgumentNullException(nameof(cells));
            }

            var list = new List<GridCoord>();
            _indices = new Dictionary<GridCoord, int>();
            foreach (var cell in cells)
            {
                if (_indices.ContainsKey(cell))
                {
                    continue;
                }

                _indices.Add(cell, list.Count);
                list.Add(cell);
            }

            _cells = list.ToArray();
            _blocked = new bool[_cells.Length];
            LocalBounds = CalculateBounds();
        }

        /// <summary>Raised when a cell becomes blocked or walkable.</summary>
        public event Action<GridMap, GridCoord> BlockedChanged;

        public IGridLayout Layout { get; }

        public int CellCount => _cells.Length;

        /// <summary>Bounds of all cell polygons in the grid's local space.</summary>
        public Rect LocalBounds { get; }

        public GridCoord GetCell(int index) => _cells[index];

        public bool Contains(GridCoord cell) => _indices.ContainsKey(cell);

        public bool TryGetIndex(GridCoord cell, out int index) => _indices.TryGetValue(cell, out index);

        public bool IsBlocked(GridCoord cell) => _indices.TryGetValue(cell, out var index) && _blocked[index];

        public bool IsBlocked(int index) => _blocked[index];

        /// <summary>True when the cell belongs to the map and is not blocked.</summary>
        public bool IsWalkable(GridCoord cell) => _indices.TryGetValue(cell, out var index) && !_blocked[index];

        public void SetBlocked(GridCoord cell, bool blocked)
        {
            if (!_indices.TryGetValue(cell, out var index) || _blocked[index] == blocked)
            {
                return;
            }

            _blocked[index] = blocked;
            BlockedChanged?.Invoke(this, cell);
        }

        /// <summary>Appends the neighbours of <paramref name="cell"/> that belong to the map.</summary>
        public void GetNeighbours(GridCoord cell, List<GridCoord> result, bool walkableOnly = false)
        {
            for (var direction = 0; direction < Layout.DirectionCount; direction++)
            {
                var neighbour = Layout.GetNeighbour(cell, direction);
                if (walkableOnly ? IsWalkable(neighbour) : Contains(neighbour))
                {
                    result.Add(neighbour);
                }
            }
        }

        private Rect CalculateBounds()
        {
            if (_cells.Length == 0)
            {
                return Rect.zero;
            }

            var corners = new Vector2[Layout.CornerCount];
            Layout.GetCorners(corners);

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            foreach (var cell in _cells)
            {
                var center = Layout.CellToLocal(cell);
                foreach (var corner in corners)
                {
                    min = Vector2.Min(min, center + corner);
                    max = Vector2.Max(max, center + corner);
                }
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}
