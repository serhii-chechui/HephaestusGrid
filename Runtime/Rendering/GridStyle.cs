using System.Collections.Generic;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>
    /// Look of a rendered grid: the base outline of every cell plus up to <see cref="MaxHighlightLayers"/>
    /// highlight layers. When a cell is in several layers, the layer with the highest index wins.
    /// </summary>
    [CreateAssetMenu(fileName = "GridStyle", menuName = "Hephaestus/Grid/Grid Style")]
    public sealed class GridStyle : ScriptableObject
    {
        /// <summary>Bit 31 of a cell state is reserved for "hidden".</summary>
        public const int MaxHighlightLayers = 31;

        [Header("Base grid")]
        [Tooltip("Outline of every cell. Adjacent cells each draw their own inset outline, so the visible line is twice this width.")]
        public Color lineColor = new Color(0.55f, 0.75f, 0.55f, 0.35f);

        [Tooltip("Fill of every cell; usually transparent.")]
        public Color fillColor = new Color(0f, 0f, 0f, 0f);

        [Tooltip("Width of a cell's own outline, in the grid's local units.")]
        [Min(0f)]
        public float lineWidth = 0.02f;

        [Header("Focus fade")]
        [Tooltip("Fade the base grid out with distance from the focus point (GridRenderer.SetFocus). 0 disables the fade.")]
        [Min(0f)]
        public float focusRadius;

        [Tooltip("Distance over which the base grid fades out beyond the focus radius.")]
        [Min(0.001f)]
        public float focusFalloff = 1f;

        [Header("Highlights")]
        public List<GridHighlightStyle> highlights = new List<GridHighlightStyle>
        {
            new GridHighlightStyle
            {
                name = "Reachable",
                fillColor = new Color(0.3f, 0.8f, 1f, 0.18f),
                lineColor = new Color(0.4f, 0.85f, 1f, 0.6f)
            },
            new GridHighlightStyle
            {
                name = "Path",
                fillColor = new Color(1f, 0.85f, 0.2f, 0.35f),
                lineColor = new Color(1f, 0.9f, 0.3f, 0.9f)
            },
            new GridHighlightStyle
            {
                name = "Target",
                fillColor = new Color(1f, 0.1f, 0.1f, 0.55f),
                lineColor = new Color(1f, 0.2f, 0.2f, 1f),
                pulseAmount = 0.4f
            },
            new GridHighlightStyle
            {
                name = "Cursor",
                fillColor = new Color(1f, 1f, 1f, 0.15f),
                lineColor = new Color(1f, 1f, 1f, 0.9f)
            }
        };

        private void OnValidate()
        {
            if (highlights.Count > MaxHighlightLayers)
            {
                highlights.RemoveRange(MaxHighlightLayers, highlights.Count - MaxHighlightLayers);
            }
        }
    }
}
