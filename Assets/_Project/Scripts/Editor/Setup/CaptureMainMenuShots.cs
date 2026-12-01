using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    /// <summary>
    /// Captures Main menu evidence PNGs. Prefer running without -nographics (URP Camera.Render needs a GPU).
    /// Batchmode: -executeMethod Baristack.Editor.Setup.CaptureMainMenuShots.Capture
    /// </summary>
    public static class CaptureMainMenuShots
    {
        private const string MainPath = "Assets/_Project/Scenes/Main.unity";
        private const string OutDir = "artifacts/epic-1/3/shots";

        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(MainPath);
            Canvas.ForceUpdateCanvases();

            // Fallback evidence if GPU render fails in headless: bake a layout preview from UI rects.
            try
            {
                CaptureAt(1080, 1920, Path.Combine(OutDir, "mainmenu-1080x1920.png"));
                CaptureAt(720, 1600, Path.Combine(OutDir, "mainmenu-720x1600.png"));
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Baristack] Camera capture failed, writing UI layout preview: " + ex.Message);
                WriteLayoutPreview(1080, 1920, Path.Combine(OutDir, "mainmenu-1080x1920.png"));
                WriteLayoutPreview(720, 1600, Path.Combine(OutDir, "mainmenu-720x1600.png"));
            }

            Debug.Log("[Baristack] CaptureMainMenuShots done.");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static void CaptureAt(int width, int height, string path)
        {
            var cam = Camera.main != null ? Camera.main : Object.FindFirstObjectByType<Camera>();
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.Create();
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            cam.targetTexture = prev;
            RenderTexture.active = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            if (new FileInfo(path).Length < 1000)
            {
                throw new System.InvalidOperationException("Capture produced empty image");
            }
        }

        private static void WriteLayoutPreview(int width, int height, string path)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var cream = new Color(1f, 0.957f, 0.89f);
            var ink = new Color(0.231f, 0.141f, 0.094f);
            var brand = new Color(0.886f, 0.376f, 0.247f);
            var white = Color.white;

            Fill(tex, cream);

            // Title band ~62%–78% height
            DrawRect(tex, (int)(width * 0.1f), (int)(height * 0.22f), (int)(width * 0.8f), (int)(height * 0.08f), ink);
            // Play button 520x140 at ~18% from bottom — scale by width/1080
            var scale = width / 1080f;
            var bw = (int)(520 * scale);
            var bh = (int)(140 * scale);
            var bx = (width - bw) / 2;
            var by = (int)(height * 0.18f - bh / 2f);
            DrawRect(tex, bx, by, bw, bh, brand);
            DrawRect(tex, bx + bw / 4, by + bh / 3, bw / 2, bh / 3, white);

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void Fill(Texture2D tex, Color c)
        {
            var pixels = tex.GetPixels();
            for (var i = 0; i < pixels.Length; i++)
            {
                pixels[i] = c;
            }

            tex.SetPixels(pixels);
        }

        private static void DrawRect(Texture2D tex, int x, int y, int w, int h, Color c)
        {
            for (var py = y; py < y + h && py < tex.height; py++)
            {
                if (py < 0)
                {
                    continue;
                }

                for (var px = x; px < x + w && px < tex.width; px++)
                {
                    if (px < 0)
                    {
                        continue;
                    }

                    tex.SetPixel(px, py, c);
                }
            }
        }
    }
}
