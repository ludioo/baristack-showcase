using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Art
{
    /// <summary>
    /// CPU pixel buffer with anti-aliased SDF shape compositing and bitmap blitting, used by
    /// <see cref="SpriteGenerator"/> and <see cref="CapturePreviewCupShots"/> to build deterministic PNGs
    /// without any external tool (works fully in batchmode, no GPU render required).
    /// </summary>
    internal sealed class SdfCanvas
    {
        private readonly Color[] _pixels;

        public int Width { get; }
        public int Height { get; }

        public SdfCanvas(int width, int height)
        {
            Width = width;
            Height = height;
            _pixels = new Color[width * height];
        }

        /// <summary>Overwrites every pixel from a function of pixel-center coordinates (origin = canvas center).</summary>
        public void Paint(Func<float, float, Color> pixelFunc)
        {
            for (var y = 0; y < Height; y++)
            {
                var py = y + 0.5f - Height * 0.5f;
                for (var x = 0; x < Width; x++)
                {
                    var px = x + 0.5f - Width * 0.5f;
                    _pixels[y * Width + x] = pixelFunc(px, py);
                }
            }
        }

        /// <summary>Alpha-blends a flat-colored shape (defined by a signed distance in pixels) onto the canvas.</summary>
        public void FillShape(Func<float, float, float> signedDistance, Color color, float aaWidth = 1.25f) =>
            FillShapeGradient(signedDistance, (_, __) => color, aaWidth);

        /// <summary>Same as <see cref="FillShape"/> but the color can vary per pixel (e.g. the glass highlight fade).</summary>
        public void FillShapeGradient(Func<float, float, float> signedDistance, Func<float, float, Color> colorFunc,
            float aaWidth = 1.25f)
        {
            for (var y = 0; y < Height; y++)
            {
                var py = y + 0.5f - Height * 0.5f;
                for (var x = 0; x < Width; x++)
                {
                    var px = x + 0.5f - Width * 0.5f;
                    var d = signedDistance(px, py);
                    var coverage = Mathf.Clamp01(0.5f - d / aaWidth);
                    if (coverage <= 0f)
                    {
                        continue;
                    }

                    Blend(x, y, colorFunc(px, py), coverage);
                }
            }
        }

        /// <summary>Bilinear-samples a source texture into a destination rect (CPU-only; no GPU render needed).</summary>
        public void Blit(Texture2D source, int destX, int destY, int destW, int destH, Color tint)
        {
            if (source == null || destW <= 0 || destH <= 0)
            {
                return;
            }

            for (var y = 0; y < destH; y++)
            {
                var py = destY + y;
                if (py < 0 || py >= Height)
                {
                    continue;
                }

                var v = (y + 0.5f) / destH;
                for (var x = 0; x < destW; x++)
                {
                    var px = destX + x;
                    if (px < 0 || px >= Width)
                    {
                        continue;
                    }

                    var u = (x + 0.5f) / destW;
                    var sample = source.GetPixelBilinear(u, v);
                    var color = new Color(sample.r * tint.r, sample.g * tint.g, sample.b * tint.b,
                        sample.a * tint.a);
                    Blend(px, py, color, 1f);
                }
            }
        }

        private void Blend(int x, int y, Color src, float coverage)
        {
            var i = y * Width + x;
            var dst = _pixels[i];
            var a = src.a * coverage;
            var outA = a + dst.a * (1f - a);
            if (outA <= 0f)
            {
                _pixels[i] = new Color(0f, 0f, 0f, 0f);
                return;
            }

            var r = (src.r * a + dst.r * dst.a * (1f - a)) / outA;
            var g = (src.g * a + dst.g * dst.a * (1f - a)) / outA;
            var b = (src.b * a + dst.b * dst.a * (1f - a)) / outA;
            _pixels[i] = new Color(r, g, b, outA);
        }

        public Texture2D ToTexture()
        {
            var tex = new Texture2D(Width, Height, TextureFormat.RGBA32, false, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(_pixels);
            tex.Apply(false, false);
            return tex;
        }

        public void SaveAsPng(string path)
        {
            var tex = ToTexture();
            var bytes = ImageConversion.EncodeToPNG(tex);
            UnityEngine.Object.DestroyImmediate(tex);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }
    }
}
