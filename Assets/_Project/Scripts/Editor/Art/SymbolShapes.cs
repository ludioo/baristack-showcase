using UnityEngine;

namespace Baristack.Editor.Art
{
    /// <summary>
    /// Polygon vertices (pixel space, centered at origin) for the 8 drink symbols in
    /// <see cref="SpriteGenerator"/>. Circle and ring are plain analytic SDFs and don't need a polygon.
    /// </summary>
    internal static class SymbolShapes
    {
        public static Vector2[] Triangle(float radius) => new[]
        {
            PointAt(90f, radius), PointAt(210f, radius), PointAt(330f, radius)
        };

        public static Vector2[] Diamond(float radius) => new[]
        {
            PointAt(0f, radius), PointAt(90f, radius), PointAt(180f, radius), PointAt(270f, radius)
        };

        public static Vector2[] Star(float outerRadius, float innerRadius)
        {
            var points = new Vector2[10];
            for (var i = 0; i < 10; i++)
            {
                var angle = 90f + i * 36f;
                var r = i % 2 == 0 ? outerRadius : innerRadius;
                points[i] = PointAt(angle, r);
            }

            return points;
        }

        public static Vector2[] Plus(float armHalfWidth, float armLength) => new[]
        {
            new Vector2(armHalfWidth, armLength), new Vector2(armHalfWidth, armHalfWidth),
            new Vector2(armLength, armHalfWidth), new Vector2(armLength, -armHalfWidth),
            new Vector2(armHalfWidth, -armHalfWidth), new Vector2(armHalfWidth, -armLength),
            new Vector2(-armHalfWidth, -armLength), new Vector2(-armHalfWidth, -armHalfWidth),
            new Vector2(-armLength, -armHalfWidth), new Vector2(-armLength, armHalfWidth),
            new Vector2(-armHalfWidth, armHalfWidth), new Vector2(-armHalfWidth, armLength)
        };

        /// <summary>
        /// Classic parametric heart curve (x = 16 sin^3 t, y = 13 cos t - 5 cos 2t - 2 cos 3t - cos 4t),
        /// sampled into a polygon. Apex points down; shifted up slightly so it sits centered in an icon box.
        /// </summary>
        public static Vector2[] Heart(float scale, int samples = 96)
        {
            var points = new Vector2[samples];
            var centerOffsetY = scale * 0.17f;
            for (var i = 0; i < samples; i++)
            {
                var t = i / (float)samples * Mathf.PI * 2f;
                var sinT = Mathf.Sin(t);
                var x = 16f * sinT * sinT * sinT;
                var y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
                points[i] = new Vector2(x * scale / 16f, y * scale / 16f + centerOffsetY);
            }

            return points;
        }

        private static Vector2 PointAt(float angleDeg, float radius)
        {
            var rad = angleDeg * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(rad) * radius, Mathf.Sin(rad) * radius);
        }
    }
}
