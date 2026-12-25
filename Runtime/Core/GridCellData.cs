using System;
using System.Collections.Generic;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Hand-authored per-level cell data: which cells are blocked. Assign it to <see cref="GridSurface.CellData"/>
    /// and every map the surface builds gets these cells blocked. Derive from it to store game-specific cell
    /// markup (exits, spawn cells, cover) in the same asset.
    /// </summary>
    [CreateAssetMenu(menuName = "Hephaestus/Grid/Grid Cell Data", fileName = "GridCellData")]
    public class GridCellData : ScriptableObject
    {
        [SerializeField] private List<Vector2Int> blockedCells = new List<Vector2Int>();

        /// <summary>Raised after the data has changed (edited, undone, reloaded).</summary>
        public event Action<GridCellData> Changed;

        public IReadOnlyList<Vector2Int> BlockedCells => blockedCells;

        public bool IsBlocked(GridCoord cell) => blockedCells.Contains(cell.ToVector2Int());

        /// <summary>Blocks or unblocks a cell. Returns true when the data changed.</summary>
        public bool SetBlocked(GridCoord cell, bool blocked)
        {
            var key = cell.ToVector2Int();
            var changed = blocked ? AddUnique(blockedCells, key) : blockedCells.Remove(key);
            if (changed)
            {
                NotifyChanged();
            }

            return changed;
        }

        public void ClearBlocked()
        {
            if (blockedCells.Count == 0)
            {
                return;
            }

            blockedCells.Clear();
            NotifyChanged();
        }

        /// <summary>Copies the data onto a freshly built map.</summary>
        public virtual void ApplyTo(GridMap map)
        {
            foreach (var cell in blockedCells)
            {
                map.SetBlocked(GridCoord.FromVector2Int(cell), true);
            }
        }

        /// <summary>
        /// Drops cells that are not part of <paramref name="map"/> (after the grid was resized). Returns how many
        /// entries were removed.
        /// </summary>
        public virtual int RemoveCellsOutside(GridMap map)
        {
            var removed = RemoveOutside(blockedCells, map);
            if (removed > 0)
            {
                NotifyChanged();
            }

            return removed;
        }

        /// <summary>Tells listeners (surfaces, editors) that the data changed.</summary>
        public void NotifyChanged() => Changed?.Invoke(this);

        protected virtual void OnValidate() => NotifyChanged();

        protected static bool AddUnique(List<Vector2Int> cells, Vector2Int cell)
        {
            if (cells.Contains(cell))
            {
                return false;
            }

            cells.Add(cell);
            return true;
        }

        protected static int RemoveOutside(List<Vector2Int> cells, GridMap map) =>
            cells.RemoveAll(cell => !map.Contains(GridCoord.FromVector2Int(cell)));
    }
}
