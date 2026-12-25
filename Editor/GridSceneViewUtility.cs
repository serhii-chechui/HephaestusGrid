using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid.Editor
{
    /// <summary>Scene-view helpers for grid tools: picking the cell under the mouse and drawing cell polygons.</summary>
    public static class GridSceneViewUtility
    {
        private static Vector2[] _localCorners = new Vector2[0];
        private static Vector3[] _worldCorners = new Vector3[0];

        /// <summary>The map cell under a GUI position of the current scene view, if there is one.</summary>
        public static bool TryPickCell(GridSurface surface, Vector2 guiPosition, out GridCoord cell)
        {
            cell = default;
            if (surface == null)
            {
                return false;
            }

            var ray = HandleUtility.GUIPointToWorldRay(guiPosition);
            var plane = new Plane(surface.transform.forward, surface.transform.position);
            if (!plane.Raycast(ray, out var distance))
            {
                return false;
            }

            return surface.TryGetCell(ray.GetPoint(distance), out cell);
        }

        /// <summary>Draws one cell as a filled polygon with an outline. Call during <see cref="EventType.Repaint"/>.</summary>
        public static void DrawCell(GridSurface surface, GridCoord cell, Color fill, Color outline)
        {
            if (!PrepareCorners(surface, cell))
            {
                return;
            }

            var previous = Handles.color;
            if (fill.a > 0f)
            {
                Handles.color = fill;
                Handles.DrawAAConvexPolygon(_worldCorners);
            }

            if (outline.a > 0f)
            {
                Handles.color = outline;
                Handles.DrawAAPolyLine(2f, _worldCorners.Length, _worldCorners);
                Handles.DrawAAPolyLine(2f, _worldCorners[_worldCorners.Length - 1], _worldCorners[0]);
            }

            Handles.color = previous;
        }

        /// <summary>Draws a set of cells stored as <see cref="Vector2Int"/> (the serialized form).</summary>
        public static void DrawCells(GridSurface surface, IReadOnlyList<Vector2Int> cells, Color fill, Color outline)
        {
            for (var i = 0; i < cells.Count; i++)
            {
                DrawCell(surface, GridCoord.FromVector2Int(cells[i]), fill, outline);
            }
        }

        private static bool PrepareCorners(GridSurface surface, GridCoord cell)
        {
            if (surface == null)
            {
                return false;
            }

            var layout = surface.Map.Layout;
            if (_localCorners.Length != layout.CornerCount)
            {
                _localCorners = new Vector2[layout.CornerCount];
                _worldCorners = new Vector3[layout.CornerCount];
            }

            layout.GetCorners(_localCorners);
            var center = layout.CellToLocal(cell);
            var matrix = surface.transform.localToWorldMatrix;
            for (var i = 0; i < _localCorners.Length; i++)
            {
                _worldCorners[i] = matrix.MultiplyPoint3x4(center + _localCorners[i]);
            }

            return true;
        }
    }
}
