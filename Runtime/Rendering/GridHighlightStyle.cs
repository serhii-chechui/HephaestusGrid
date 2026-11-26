using System;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>How the cells of one highlight layer (reachable, path, target, cursor, ...) look.</summary>
    [Serializable]
    public sealed class GridHighlightStyle
    {
        [Tooltip("Name of the layer, for the inspector only.")]
        public string name = "Highlight";

        public Color fillColor = new Color(1f, 0.1f, 0.1f, 0.55f);

        public Color lineColor = new Color(1f, 0.2f, 0.2f, 0.9f);

        [Tooltip("How much the alpha dips while pulsing (0 = steady).")]
        [Range(0f, 1f)]
        public float pulseAmount;

        [Tooltip("Pulse speed in radians per second.")]
        public float pulseSpeed = 6f;
    }
}
