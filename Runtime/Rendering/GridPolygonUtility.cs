using UnityEngine;

namespace WTFGames.Hephaestus.Grid
{
    /// <summary>Geometry helpers for cell polygons.</summary>
    public static class GridPolygonUtility
    {
        /// <summary>
        /// Moves every edge of a convex polygon inwards by <paramref name="width"/> (mitered corners), so a band of
        /// constant width lies between the polygon and the result. Works for either winding order.
        /// </summary>
        public static void Inset(Vector2[] corners, int count, float width, Vector2[] result)
        {
            var signedArea = 0f;
            for (var i = 0; i < count; i++)
            {
                var a = corners[i];
                var b = corners[(i + 1) % count];
                signedArea += a.x * b.y - b.x * a.y;
            }

            // Inward normal of an edge is the edge direction rotated towards the polygon interior.
            var winding = signedArea >= 0f ? 1f : -1f;

            for (var i = 0; i < count; i++)
            {
                var previous = corners[(i + count - 1) % count];
                var current = corners[i];
                var next = corners[(i + 1) % count];

                var inPrevious = InwardNormal(current - previous, winding);
                var inNext = InwardNormal(next - current, winding);
                var miter = (inPrevious + inNext).normalized;
                var cos = Vector2.Dot(miter, inPrevious);
                var length = cos > 1e-4f ? width / cos : width;

                result[i] = current + miter * length;
            }
        }

        /// <summary>Largest distance from the cell center to a corner.</summary>
        public static float BoundingRadius(Vector2[] corners, int count)
        {
            var radius = 0f;
            for (var i = 0; i < count; i++)
            {
                radius = Mathf.Max(radius, corners[i].magnitude);
            }

            return radius;
        }

        private static Vector2 InwardNormal(Vector2 edge, float winding)
        {
            var direction = edge.normalized;
            return new Vector2(-direction.y, direction.x) * winding;
        }
    }
}
