using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WTFGames.Hephaestus.Grid.Editor
{
    /// <summary>
    /// Marks the blocked cells of every <see cref="GridSurface"/> with <see cref="GridSurface.CellData"/> in red, in the
    /// scene view only (Handles never reach the game view or builds). Games add their own markup through
    /// <see cref="DrawingSurface"/>.
    /// </summary>
    [InitializeOnLoad]
    public static class GridCellDataSceneOverlay
    {
        private const string EnabledKey = "Hephaestus.Grid.CellDataOverlay.Enabled";

        private static readonly List<GridSurface> Surfaces = new List<GridSurface>();
        private static bool _surfacesDirty = true;

        static GridCellDataSceneOverlay()
        {
            SceneView.duringSceneGui += OnSceneGUI;
            EditorApplication.hierarchyChanged += OnHierarchyChanged;
        }

        /// <summary>Raised during scene-view repaint for each surface that has cell data, after the blocked cells.</summary>
        public static event Action<GridSurface, GridCellData> DrawingSurface;

        public static Color BlockedFill { get; set; } = new Color(0.9f, 0.1f, 0.1f, 0.45f);

        public static Color BlockedOutline { get; set; } = new Color(1f, 0.25f, 0.25f, 0.9f);

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(EnabledKey, true);
            set
            {
                EditorPrefs.SetBool(EnabledKey, value);
                SceneView.RepaintAll();
            }
        }

        private static void OnHierarchyChanged()
        {
            _surfacesDirty = true;
        }

        private static void OnSceneGUI(SceneView sceneView)
        {
            if (!Enabled || Event.current.type != EventType.Repaint)
            {
                return;
            }

            if (_surfacesDirty)
            {
                Surfaces.Clear();
                Surfaces.AddRange(Object.FindObjectsByType<GridSurface>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
                _surfacesDirty = false;
            }

            foreach (var surface in Surfaces)
            {
                if (surface == null || !surface.isActiveAndEnabled || surface.CellData == null)
                {
                    continue;
                }

                GridSceneViewUtility.DrawCells(surface, surface.CellData.BlockedCells, BlockedFill, BlockedOutline);
                DrawingSurface?.Invoke(surface, surface.CellData);
            }
        }
    }
}
