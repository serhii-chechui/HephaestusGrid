using System.Runtime.InteropServices;
using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>GPU layout of one style entry; must match <c>GridStyleGpu</c> in GridCommon.hlsl.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal struct GridStyleGpu
    {
        public const int Stride = sizeof(float) * 12;

        public Vector4 Fill;
        public Vector4 Line;

        /// <summary>x = pulse amount, y = pulse speed, z = 1 when the focus fade applies, w unused.</summary>
        public Vector4 Pulse;
    }
}
