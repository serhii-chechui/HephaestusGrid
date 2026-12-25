using UnityEditor;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid.Editor
{
    /// <summary>
    /// Scene-view brush over a <see cref="GridSurface"/>: left click/drag paints cells, Shift+left click/drag erases.
    /// It takes the default control while active, so clicks don't select scene objects. Call
    /// <see cref="OnSceneGUI"/> from a <c>SceneView.duringSceneGui</c> handler.
    /// </summary>
    public sealed class GridCellPainter
    {
        private static readonly int PainterHint = "HephaestusGridCellPainter".GetHashCode();

        private bool _hasLastCell;
        private GridCoord _lastCell;

        public bool HasHoverCell { get; private set; }

        public GridCoord HoverCell { get; private set; }

        public Color HoverColor { get; set; } = new Color(1f, 1f, 1f, 0.9f);

        /// <summary>Handles the current scene-view event. Returns true when a cell was painted.</summary>
        public bool OnSceneGUI(GridSurface surface, GridCellPaintHandler paint)
        {
            if (surface == null || paint == null)
            {
                return false;
            }

            var controlId = GUIUtility.GetControlID(PainterHint, FocusType.Passive);
            var current = Event.current;
            var painted = false;

            switch (current.GetTypeForControl(controlId))
            {
                case EventType.Layout:
                    HandleUtility.AddDefaultControl(controlId);
                    break;

                case EventType.MouseMove:
                    UpdateHover(surface, current.mousePosition);
                    break;

                case EventType.MouseDown:
                    if (current.button == 0 && !current.alt)
                    {
                        GUIUtility.hotControl = controlId;
                        _hasLastCell = false;
                        UpdateHover(surface, current.mousePosition);
                        painted = PaintHover(paint, current.shift);
                        current.Use();
                    }

                    break;

                case EventType.MouseDrag:
                    if (GUIUtility.hotControl == controlId)
                    {
                        UpdateHover(surface, current.mousePosition);
                        painted = PaintHover(paint, current.shift);
                        current.Use();
                    }

                    break;

                case EventType.MouseUp:
                    if (GUIUtility.hotControl == controlId && current.button == 0)
                    {
                        GUIUtility.hotControl = 0;
                        _hasLastCell = false;
                        current.Use();
                    }

                    break;

                case EventType.MouseLeaveWindow:
                    HasHoverCell = false;
                    HandleUtility.Repaint();
                    break;

                case EventType.Repaint:
                    if (HasHoverCell)
                    {
                        GridSceneViewUtility.DrawCell(surface, HoverCell, Color.clear, HoverColor);
                    }

                    break;
            }

            return painted;
        }

        private void UpdateHover(GridSurface surface, Vector2 mousePosition)
        {
            var hasCell = GridSceneViewUtility.TryPickCell(surface, mousePosition, out var cell);
            if (hasCell != HasHoverCell || cell != HoverCell)
            {
                HasHoverCell = hasCell;
                HoverCell = cell;
                HandleUtility.Repaint();
            }
        }

        private bool PaintHover(GridCellPaintHandler paint, bool erase)
        {
            // One stroke touches every cell once, however long the mouse stays over it.
            if (!HasHoverCell || (_hasLastCell && _lastCell == HoverCell))
            {
                return false;
            }

            _hasLastCell = true;
            _lastCell = HoverCell;
            paint(HoverCell, erase);
            return true;
        }
    }
}
