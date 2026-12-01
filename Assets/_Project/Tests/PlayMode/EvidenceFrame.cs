using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Baristack.Tests.PlayMode
{
    internal static class EvidenceFrame
    {
        internal static void Capture(string state, Action beforeRender = null, bool extended = false)
        {
            var output = Environment.GetEnvironmentVariable("BARISTACK_SHOTS_DIR");
            if (string.IsNullOrWhiteSpace(output))
            {
                return;
            }

            Directory.CreateDirectory(output);
            Take(output, state, 1080, 1920, beforeRender);
            Take(output, state, 720, 1600, beforeRender);
            if (extended)
            {
                Take(output, state, 1440, 3200, beforeRender);
                Take(output, state, 390, 844, beforeRender);
            }
        }

        internal static IEnumerator Record(string clip, float seconds, Action beforeRender = null)
        {
            var output = Environment.GetEnvironmentVariable("BARISTACK_VIDEO_DIR");
            if (string.IsNullOrWhiteSpace(output))
            {
                yield break;
            }

            const int width = 540;
            const int height = 960;
            const double frameInterval = 1d / 24d;
            var folder = Path.Combine(output, clip);
            Directory.CreateDirectory(folder);
            using var timeline = new StreamWriter(Path.Combine(folder, "frames.ffconcat"));
            timeline.WriteLine("ffconcat version 1.0");

            var start = Time.realtimeSinceStartupAsDouble;
            var end = start + seconds;
            var last = start;
            var next = start;
            var frame = 0;
            string file = null;
            while (Time.realtimeSinceStartupAsDouble < end)
            {
                var now = Time.realtimeSinceStartupAsDouble;
                if (now >= next)
                {
                    if (file != null)
                    {
                        timeline.WriteLine("duration " + (now - last).ToString("F6", CultureInfo.InvariantCulture));
                    }

                    var name = $"frame-{frame++:0000}";
                    file = $"file '{name}-{width}x{height}.png'";
                    Take(folder, name, width, height, beforeRender);
                    timeline.WriteLine(file);
                    last = now;
                    next = now + frameInterval;
                }

                yield return null;
            }

            if (file != null)
            {
                timeline.WriteLine("duration " + Math.Max(frameInterval, end - last).ToString("F6", CultureInfo.InvariantCulture));
                timeline.WriteLine(file);
            }
        }

        private static void Take(string output, string state, int width, int height, Action beforeRender)
        {
            var camera = Camera.main;
            var canvas = Object.FindFirstObjectByType<Canvas>().rootCanvas;
            var originalScale = canvas.scaleFactor;
            var previousTarget = camera.targetTexture;
            var previousActive = RenderTexture.active;
            var render = RenderTexture.GetTemporary(width, height, 24);
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = render;
                canvas.scaleFactor = Mathf.Sqrt(width / 1080f * height / 1920f);
                Canvas.ForceUpdateCanvases();
                beforeRender?.Invoke();
                camera.Render();
                RenderTexture.active = render;
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(Path.Combine(output, $"{state}-{width}x{height}.png"), pixels.EncodeToPNG());
            }
            finally
            {
                canvas.scaleFactor = originalScale;
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(render);
                Object.Destroy(pixels);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
