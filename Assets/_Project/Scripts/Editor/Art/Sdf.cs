using UnityEngine;

namespace Baristack.Editor.Art
{
    /// <summary>
    /// Pixel-space signed distance functions for shapes used by <see cref="SpriteGenerator"/>.
    /// All take coordinates relative to a shape-local origin and return a distance in pixels
    /// (negative = inside, 0 = edge, positive = outside), so a single anti-aliasing routine
    /// (<see cref="SdfCanvas"/>) can rasterize every shape consistently.
    /// </summary>
    internal static class Sdf
    {
        /// <summary>Rounded rectangle, same radius on every corner.</summary>
        public static float RoundRect(float x, float y, float halfW, float halfH, float radius)
        {
            var qx = Mathf.Abs(x) - halfW + radius;
            var qy = Mathf.Abs(y) - halfH + radius;
            var ox = Mathf.Max(qx, 0f);
            var oy = Mathf.Max(qy, 0f);
            var outside = Mathf.Sqrt(ox * ox + oy * oy);
            var inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - radius;
        }

        /// <summary>Rounded rectangle with an independent radius per corner (e.g. a rounded-bottom liquid segment).</summary>
        public static float RoundRectAsym(float x, float y, float halfW, float halfH,
            float radiusTopLeft, float radiusTopRight, float radiusBottomLeft, float radiusBottomRight)
        {
            var topOrBottom = x > 0f
                ? (y > 0f ? radiusTopRight : radiusBottomRight)
                : (y > 0f ? radiusTopLeft : radiusBottomLeft);
            return RoundRect(x, y, halfW, halfH, topOrBottom);
        }

        public static float Circle(float x, float y, float radius) => Mathf.Sqrt(x * x + y * y) - radius;

        /// <summary>Ring / open circle outline.</summary>
        public static float Annulus(float x, float y, float radius, float thickness) =>
            Mathf.Abs(Circle(x, y, radius)) - thickness;

        /// <summary>
        /// Distance to a closed polygon (used for triangle, diamond, square, star, plus, heart),
        /// via nearest-edge distance plus an even-odd point-in-polygon test for the sign.
        /// </summary>
        public static float Polygon(float x, float y, Vector2[] points)
        {
            var count = points.Length;
            var bestDistSq = DistanceSqToSegment(x, y, points[count - 1], points[0]);
            var inside = false;
            for (var i = 0; i < count; i++)
            {
                var a = points[i];
                var b = points[(i + 1) % count];
                var segDistSq = DistanceSqToSegment(x, y, a, b);
                if (segDistSq < bestDistSq)
                {
                    bestDistSq = segDistSq;
                }

                var crosses = a.y > y != b.y > y &&
                              x < (b.x - a.x) * (y - a.y) / (b.y - a.y) + a.x;
                if (crosses)
                {
                    inside = !inside;
                }
            }

            var dist = Mathf.Sqrt(bestDistSq);
            return inside ? -dist : dist;
        }

        private static float DistanceSqToSegment(float px, float py, Vector2 a, Vector2 b)
        {
            var abx = b.x - a.x;
            var aby = b.y - a.y;
            var apx = px - a.x;
            var apy = py - a.y;
            var abLenSq = abx * abx + aby * aby;
            var t = abLenSq > 0f ? Mathf.Clamp01((apx * abx + apy * aby) / abLenSq) : 0f;
            var cx = a.x + abx * t;
            var cy = a.y + aby * t;
            var dx = px - cx;
            var dy = py - cy;
            return dx * dx + dy * dy;
        }
    }
}
