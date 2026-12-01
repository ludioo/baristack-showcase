using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Baristack.Editor.Art
{
    /// <summary>Composes release art from the shipped cup sprites and Fredoka wordmark.</summary>
    public static class IconComposer
    {
        private const string ReleaseArt = "Assets/_Project/Art/Release";
        private const string StoreOutput = "artifacts/store";
        private const string ProofOutput = "artifacts/epic-34/35/shots";
        private const string IconName = "baristack-icon.png";
        private const string ForegroundName = "baristack-adaptive-foreground.png";
        private const string BackgroundName = "baristack-adaptive-background.png";
        private const string SplashName = "baristack-splash-logo.png";
        private const int IconSize = 512;
        private const string FredokaBold = "Assets/_Project/Fonts/Fredoka/Fredoka-Bold-SDF.asset";
        private const string Title = "Baristack";

        private static readonly Color32 Cream = new Color32(255, 244, 227, 255);
        private static readonly Color32 Latte = new Color32(243, 221, 191, 255);
        private static readonly Color32 Espresso = new Color32(59, 36, 24, 255);
        private static readonly Color32 Terracotta = new Color32(226, 96, 63, 255);
        private static readonly Color32 Teal = new Color32(47, 163, 154, 255);

        [MenuItem("Baristack/Art/Compose Release Art")]
        public static void Compose()
        {
            var body = ReadGeneratedSprite("cup_body");
            var outline = ReadGeneratedSprite("cup_outline");
            var highlight = ReadGeneratedSprite("cup_highlight");
            var bottom = ReadGeneratedSprite("liquid_bottom");
            var middle = ReadGeneratedSprite("liquid_mid");
            var mark = new SdfCanvas(272, 282);
            DrawCup(mark, body, outline, highlight, bottom, middle);
            var motif = mark.ToTexture();
            var wordmark = RenderWordmark();
            try
            {
                WriteIcons(motif);
                var cover = new SdfCanvas(630, 500);
                PaintBackground(cover);
                cover.FillShape((x, y) => Sdf.Circle(x, y + 55f, 154f), Cream);
                cover.Blit(motif, 179, 70, 272, 282, Color.white);
                DrawWordmark(cover, wordmark, 315, 386, 448);
                cover.SaveAsPng(Path.Combine(StoreOutput, "baristack-cover.png"));

                var splash = new SdfCanvas(760, 260);
                splash.Blit(motif, 36, 49, 158, 163, Color.white);
                DrawWordmark(splash, wordmark, 463, 130, 490);
                splash.SaveAsPng(Path.Combine(ReleaseArt, SplashName));

                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                Import(SplashName, TextureImporterType.Sprite);
                Import(IconName, TextureImporterType.Default);
                Import(ForegroundName, TextureImporterType.Default);
                Import(BackgroundName, TextureImporterType.Default);
                ApplyPlayerSettings();
                AssetDatabase.SaveAssets();
                Debug.Log("[Baristack] Composed release art in artifacts/store.");
            }
            finally
            {
                Object.DestroyImmediate(wordmark);
                Object.DestroyImmediate(motif);
            }
        }

        /// <summary>Applies the committed release art to the Android launcher and Unity splash.</summary>
        public static void ApplyPlayerSettings()
        {
            var icon = RequireAsset<Texture2D>(ReleaseArt + "/" + IconName);
            var foreground = RequireAsset<Texture2D>(ReleaseArt + "/" + ForegroundName);
            var background = RequireAsset<Texture2D>(ReleaseArt + "/" + BackgroundName);
            SetAndroidIcons(AndroidPlatformIconKind.Adaptive, background, foreground);
            var target = NamedBuildTarget.Android;
            var legacyIcons = new Texture2D[PlayerSettings.GetIconSizes(target, IconKind.Application).Length];
            for (var i = 0; i < legacyIcons.Length; i++)
            {
                legacyIcons[i] = icon;
            }

            PlayerSettings.SetIcons(target, legacyIcons, IconKind.Application);

            var logo = RequireAsset<Sprite>(ReleaseArt + "/" + SplashName);
            PlayerSettings.SplashScreen.show = true;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.background = null;
            PlayerSettings.SplashScreen.backgroundPortrait = null;
            PlayerSettings.SplashScreen.backgroundColor = Cream;
            PlayerSettings.SplashScreen.overlayOpacity = 0f;
            PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, logo) };
        }

        [MenuItem("Baristack/Art/Export Store Screenshots")]
        public static void ExportScreenshots()
        {
            var shots = Environment.GetEnvironmentVariable("BARISTACK_SHOTS_DIR");
            if (string.IsNullOrWhiteSpace(shots))
            {
                shots = ProofOutput;
            }

            Directory.CreateDirectory(StoreOutput);
            ExportScreenshot(shots, "main-menu", "01-main-menu.png");
            ExportScreenshot(shots, "gameplay-hud", "02-gameplay.png");
            ExportScreenshot(shots, "juice-normal-result", "03-level-complete.png");
        }

        private static void ExportScreenshot(string shots, string state, string fileName)
        {
            var path = Path.Combine(shots, state + "-1080x1920.png");
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("Run the PlayMode screenshot capture first.", path);
            }

            var pixels = new Texture2D(2, 2, TextureFormat.RGB24, false);
            try
            {
                var bytes = File.ReadAllBytes(path);
                if (!ImageConversion.LoadImage(pixels, bytes) || pixels.width != 1080 || pixels.height != 1920)
                {
                    throw new InvalidOperationException("Store screenshot must be 1080×1920: " + path);
                }

                File.WriteAllBytes(Path.Combine(StoreOutput, fileName), bytes);
            }
            finally
            {
                Object.DestroyImmediate(pixels);
            }
        }

        private static void WriteIcons(Texture2D motif)
        {
            var background = new SdfCanvas(IconSize, IconSize);
            PaintBackground(background);
            background.SaveAsPng(Path.Combine(StoreOutput, BackgroundName));

            var foreground = new SdfCanvas(IconSize, IconSize);
            // The 66dp safe area in the 108dp adaptive layer must contain the entire cup.
            foreground.Blit(motif, 137, 132, 238, 248, Color.white);
            foreground.SaveAsPng(Path.Combine(StoreOutput, ForegroundName));

            var icon = new SdfCanvas(IconSize, IconSize);
            PaintBackground(icon);
            icon.FillShape((x, y) => Sdf.Circle(x, y, 172f), Cream);
            icon.Blit(motif, 109, 115, 294, 282, Color.white);
            icon.SaveAsPng(Path.Combine(StoreOutput, IconName));

            Directory.CreateDirectory(ReleaseArt);
            foreach (var file in new[] { IconName, ForegroundName, BackgroundName })
            {
                File.Copy(Path.Combine(StoreOutput, file), Path.Combine(ReleaseArt, file), true);
            }

            var backgroundTexture = background.ToTexture();
            var foregroundTexture = foreground.ToTexture();
            var layered = new SdfCanvas(IconSize, IconSize);
            layered.Blit(backgroundTexture, 0, 0, IconSize, IconSize, Color.white);
            layered.Blit(foregroundTexture, 0, 0, IconSize, IconSize, Color.white);
            var raw = layered.ToTexture();
            try
            {
                SaveMaskPreview(raw, "launcher-circle.png", (x, y) => Sdf.Circle(x, y, 170f));
                SaveMaskPreview(raw, "launcher-rounded-square.png", (x, y) => Sdf.RoundRect(x, y, 170f, 170f, 40f));
            }
            finally
            {
                Object.DestroyImmediate(raw);
                Object.DestroyImmediate(foregroundTexture);
                Object.DestroyImmediate(backgroundTexture);
            }
        }

        private static void SaveMaskPreview(Texture2D source, string name, Func<float, float, float> distance)
        {
            var masked = new SdfCanvas(IconSize, IconSize);
            masked.FillShapeGradient(distance, (x, y) => source.GetPixelBilinear(
                (x + IconSize / 2f) / IconSize, (y + IconSize / 2f) / IconSize));
            masked.SaveAsPng(Path.Combine(ProofOutput, name));
        }

        private static void PaintBackground(SdfCanvas canvas)
        {
            canvas.Paint((_, y) => Color.Lerp(Latte, Cream, y / canvas.Height + 0.5f));
        }

        private static void DrawCup(SdfCanvas canvas, Texture2D body, Texture2D outline, Texture2D highlight,
            Texture2D bottom, Texture2D middle)
        {
            canvas.Blit(body, 0, 0, 272, 282, Color.white);
            canvas.Blit(bottom, 38, 18, 196, 63, Espresso);
            canvas.Blit(middle, 32, 78, 208, 61, Terracotta);
            canvas.Blit(middle, 28, 137, 216, 61, Teal);
            canvas.Blit(highlight, 0, 0, 272, 282, Color.white);
            canvas.Blit(outline, 0, 0, 272, 282, Color.white);
        }

        private static Texture2D RenderWordmark()
        {
            var font = RequireAsset<TMP_FontAsset>(FredokaBold);
            var glyphs = new (UnityEngine.TextCore.Glyph Glyph, Vector2Int Origin)[Title.Length];
            var min = Vector2Int.zero;
            var max = Vector2Int.zero;
            var advance = 0f;
            for (var i = 0; i < Title.Length; i++)
            {
                var glyph = font.characterLookupTable[Title[i]].glyph;
                var metrics = glyph.metrics;
                var rect = glyph.glyphRect;
                var origin = new Vector2Int(Mathf.RoundToInt(advance + metrics.horizontalBearingX),
                    Mathf.RoundToInt(metrics.horizontalBearingY) - rect.height);
                glyphs[i] = (glyph, origin);
                min = Vector2Int.Min(min, origin);
                max = Vector2Int.Max(max, origin + new Vector2Int(rect.width, rect.height));
                advance += metrics.horizontalAdvance;
            }

            const int padding = 2;
            var size = max - min + Vector2Int.one * (padding * 2);
            var pixels = new Color32[size.x * size.y];
            foreach (var (glyph, origin) in glyphs)
            {
                var atlas = font.atlasTextures[glyph.atlasIndex];
                var rect = glyph.glyphRect;
                var start = origin - min + Vector2Int.one * padding;
                for (var y = 0; y < rect.height; y++)
                {
                    for (var x = 0; x < rect.width; x++)
                    {
                        var alpha = atlas.GetPixel(rect.x + x, rect.y + y).a;
                        var coverage = Mathf.InverseLerp(0.44f, 0.56f, alpha);
                        var index = (start.y + y) * size.x + start.x + x;
                        if (coverage * 255f > pixels[index].a)
                        {
                            var color = Espresso;
                            color.a = (byte)Mathf.RoundToInt(coverage * 255f);
                            pixels[index] = color;
                        }
                    }
                }
            }

            var texture = new Texture2D(size.x, size.y, TextureFormat.RGBA32, false, false);
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static void DrawWordmark(SdfCanvas destination, Texture2D wordmark, int centerX, int centerY, int width)
        {
            var height = Mathf.RoundToInt(width * wordmark.height / (float)wordmark.width);
            destination.Blit(wordmark, centerX - width / 2, centerY - height / 2, width, height, Color.white);
        }

        private static Texture2D ReadGeneratedSprite(string name)
        {
            var path = SpriteGenerator.OutDir + "/" + name + ".png";
            return RequireAsset<Texture2D>(path);
        }

        private static T RequireAsset<T>(string path) where T : Object
        {
            return AssetDatabase.LoadAssetAtPath<T>(path) ??
                throw new InvalidOperationException("Release art asset is missing: " + path);
        }

        private static void Import(string name, TextureImporterType type)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(ReleaseArt + "/" + name);
            importer.textureType = type;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.alphaIsTransparency = true;
            if (type == TextureImporterType.Sprite)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
            }

            importer.SaveAndReimport();
        }

        private static void SetAndroidIcons(PlatformIconKind kind, params Texture2D[] textures)
        {
            var target = NamedBuildTarget.Android;
            var slots = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var slot in slots)
            {
                slot.SetTextures(textures);
            }

            PlayerSettings.SetPlatformIcons(target, kind, slots);
        }
    }
}
