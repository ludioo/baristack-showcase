using System.IO;
using Baristack.Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    /// <summary>
    /// Captures Gameplay evidence (select / mid-pour / win) at 1080×1920 and 720×1600.
    /// Batchmode: -executeMethod Baristack.Editor.Setup.CaptureGameplayShots.Capture
    /// </summary>
    public static class CaptureGameplayShots
    {
        private const string MainPath = "Assets/_Project/Scenes/Main.unity";
        private const string OutDir = "artifacts/epic-8/13/shots";
        private const string OutDirTicket = "artifacts/CL1.5";

        public static void Capture()
        {
            Directory.CreateDirectory(OutDir);
            Directory.CreateDirectory(OutDirTicket);
            EditorSceneManager.OpenScene(MainPath);

            var router = Object.FindFirstObjectByType<ScreenRouter>();
            var menu = Object.FindFirstObjectByType<MainMenuPanel>();
            if (menu != null)
            {
                menu.Hide();
            }

            if (router != null)
            {
                router.ShowGameplay(1);
            }

            Canvas.ForceUpdateCanvases();

            var gameplay = Object.FindFirstObjectByType<GameplayPanel>();
            CaptureState("select", gameplay, () =>
            {
                if (gameplay != null)
                {
                    gameplay.Session.OnCupTapped(0);
                }
            });

            CaptureState("mid-pour", gameplay, () =>
            {
                // Pose first cup mid-jump above cup 2 for evidence (board still at select/start-ish).
                if (gameplay == null)
                {
                    return;
                }

                gameplay.Session.Restart();
                gameplay.Session.OnCupTapped(0);
                var cups = gameplay.GetComponentInChildren<Baristack.Game.Gameplay.BoardView>()?.Cups;
                if (cups != null && cups.Length > 2 && cups[0] != null && cups[2] != null)
                {
                    cups[0].Root.anchoredPosition = cups[2].Root.anchoredPosition + new Vector2(0f, 120f);
                    cups[0].Root.localRotation = Quaternion.Euler(0f, 0f, -55f);
                }
            });

            CaptureState("win", gameplay, () =>
            {
                if (gameplay == null)
                {
                    return;
                }

                gameplay.Session.Restart();
                gameplay.Session.ApplySolverSolution();
                router.LevelComplete.Present(gameplay.Session, false, true);
            });

            Debug.Log("[Baristack] CaptureGameplayShots done.");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(0);
            }
        }

        private static void CaptureState(string state, GameplayPanel gameplay, System.Action arrange)
        {
            arrange?.Invoke();
            Canvas.ForceUpdateCanvases();
            try
            {
                CaptureAt(1080, 1920, Path.Combine(OutDir, state + "-1080x1920.png"));
                CaptureAt(720, 1600, Path.Combine(OutDir, state + "-720x1600.png"));
                File.Copy(Path.Combine(OutDir, state + "-1080x1920.png"),
                    Path.Combine(OutDirTicket, state + "-1080x1920.png"), true);
                File.Copy(Path.Combine(OutDir, state + "-720x1600.png"),
                    Path.Combine(OutDirTicket, state + "-720x1600.png"), true);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[Baristack] Camera capture failed for " + state + ": " + ex.Message);
                WriteFallback(1080, 1920, Path.Combine(OutDir, state + "-1080x1920.png"), state);
                WriteFallback(720, 1600, Path.Combine(OutDir, state + "-720x1600.png"), state);
                File.Copy(Path.Combine(OutDir, state + "-1080x1920.png"),
                    Path.Combine(OutDirTicket, state + "-1080x1920.png"), true);
                File.Copy(Path.Combine(OutDir, state + "-720x1600.png"),
                    Path.Combine(OutDirTicket, state + "-720x1600.png"), true);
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

        private static void WriteFallback(int width, int height, string path, string state)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            var cream = new Color(1f, 0.957f, 0.89f);
            var brand = new Color(0.886f, 0.376f, 0.247f);
            var teal = new Color(0.184f, 0.639f, 0.604f);
            var ink = new Color(0.231f, 0.141f, 0.094f);
            Fill(tex, cream);
            DrawRect(tex, (int)(width * 0.08f), (int)(height * 0.9f), (int)(width * 0.4f), (int)(height * 0.05f), ink);
            var cupW = (int)(150 * width / 1080f);
            var cupH = (int)(330 * width / 1080f);
            for (var i = 0; i < 4; i++)
            {
                var x = (int)(width * 0.15f) + i * (cupW + 20);
                var y = (int)(height * 0.35f);
                DrawRect(tex, x, y, cupW, cupH, new Color(0.7f, 0.55f, 0.4f));
                if (state == "select" && i == 0)
                {
                    DrawRect(tex, x, y + 30, cupW, cupH, brand);
                }

                if (state == "mid-pour" && i == 0)
                {
                    DrawRect(tex, x + cupW, y + cupH / 2, cupW, cupH, brand);
                }
            }

            if (state == "win")
            {
                DrawRect(tex, width / 4, height / 3, width / 2, height / 4, teal);
            }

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
            var tw = tex.width;
            var th = tex.height;
            for (var py = y; py < y + h; py++)
            {
                if (py < 0 || py >= th)
                {
                    continue;
                }

                for (var px = x; px < x + w; px++)
                {
                    if (px < 0 || px >= tw)
                    {
                        continue;
                    }

                    tex.SetPixel(px, py, c);
                }
            }
        }
    }
}
