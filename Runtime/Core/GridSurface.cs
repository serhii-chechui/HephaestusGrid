using System;
using System.Collections.Generic;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Places a <see cref="GridMap"/> in the scene. The map lives in this transform's local XY plane; subclasses
    /// (one per grid kind) decide the layout and which cells exist. Gameplay code converts between world positions
    /// and cells through this component.
    /// </summary>
    [ExecuteAlways]
    public abstract class GridSurface : MonoBehaviour
    {
        private const int MaxGizmoCells = 4096;

        private GridMap _map;

        /// <summary>Raised after the map has been (re)built. Old map references are stale after this.</summary>
        public event Action<GridSurface> Rebuilt;

        /// <summary>The current map. Built on first access.</summary>
        public GridMap Map
        {
            get
            {
                if (_map == null)
                {
                    Rebuild();
                }

                return _map;
            }
        }

        /// <summary>Incremented on every rebuild, so observers can detect a new map without an event.</summary>
        public int Version { get; private set; }

        /// <summary>Builds a new map from the current settings and notifies subscribers.</summary>
        public void Rebuild()
        {
            var layout = CreateLayout();
            _map = new GridMap(layout, CreateCells(layout));
            Version++;
            Rebuilt?.Invoke(this);
        }

        public Vector3 CellToWorld(GridCoord cell) => transform.TransformPoint(Map.Layout.CellToLocal(cell));

        /// <summary>The cell under a world position. It may lie outside the map; see <see cref="TryGetCell"/>.</summary>
        public GridCoord WorldToCell(Vector3 worldPosition) =>
            Map.Layout.LocalToCell(transform.InverseTransformPoint(worldPosition));

        /// <summary>The map cell under a world position, if there is one.</summary>
        public bool TryGetCell(Vector3 worldPosition, out GridCoord cell)
        {
            cell = WorldToCell(worldPosition);
            return Map.Contains(cell);
        }

        /// <summary>Creates the layout from the component's settings.</summary>
        protected abstract IGridLayout CreateLayout();

        /// <summary>Enumerates the cells that belong to the map.</summary>
        protected abstract IEnumerable<GridCoord> CreateCells(IGridLayout layout);

        /// <summary>Call from subclasses when a setting that affects the map changes.</summary>
        protected void MarkDirty()
        {
            _map = null;
            Version++;
        }

        protected virtual void OnValidate()
        {
            MarkDirty();
        }

        protected virtual void OnDrawGizmosSelected()
        {
            var map = Map;
            if (map.CellCount == 0 || map.CellCount > MaxGizmoCells)
            {
                return;
            }

            var corners = new Vector2[map.Layout.CornerCount];
            map.Layout.GetCorners(corners);

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.6f);
            for (var i = 0; i < map.CellCount; i++)
            {
                var center = map.Layout.CellToLocal(map.GetCell(i));
                for (var c = 0; c < corners.Length; c++)
                {
                    var next = corners[(c + 1) % corners.Length];
                    Gizmos.DrawLine(center + corners[c], center + next);
                }
            }

            Gizmos.matrix = Matrix4x4.identity;
        }
    }
}
