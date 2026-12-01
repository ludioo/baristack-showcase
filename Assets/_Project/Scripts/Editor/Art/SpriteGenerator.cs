using System;
using System.IO;
using Baristack.Game.Content;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Baristack.Editor.Art
{
    /// <summary>Deterministic procedural sprites for cups, liquids, symbols, and chrome.</summary>
    public static class SpriteGenerator
    {
        internal const string OutDir = "Assets/_Project/Art/Generated";
        internal const string DrinkCatalogPath = "Assets/_Project/Content/DrinkCatalog.asset";
        private const int Seed = 20261127;
        private const string TutorialHand = "tutorial-hand";

        [MenuItem("Baristack/Art/Generate Sprites")]
        public static void Generate()
        {
            Directory.CreateDirectory(OutDir.Replace('\\', '/'));
            Write("cup_body", DrawCupBody(128, 256));
            Write("cup_outline", DrawCupOutline(128, 256));
            Write("cup_highlight", DrawCupHighlight(128, 256));
            Write("liquid_bottom", DrawLiquid(64, 64, true));
            Write("liquid_mid", DrawLiquid(64, 48, false));
            Write("symbol_circle", DrawSymbol(64, SymbolKind.Circle));
            Write("symbol_triangle", DrawSymbol(64, SymbolKind.Triangle));
            Write("symbol_heart", DrawSymbol(64, SymbolKind.Heart));
            Write("symbol_diamond", DrawSymbol(64, SymbolKind.Diamond));
            Write("symbol_square", DrawSymbol(64, SymbolKind.Square));
            Write("symbol_star", DrawSymbol(64, SymbolKind.Star));
            Write("symbol_plus", DrawSymbol(64, SymbolKind.Plus));
            Write("symbol_ring", DrawSymbol(64, SymbolKind.Ring));
            Write("bg_gradient", DrawBgGradient(256, 512));
            Write("counter", DrawCounter(512, 64));
            Write("coin", DrawCoin(64));
            Write("glow", DrawGlow(128));
            Write(TutorialHand, DrawTutorialHand(128));
            Write("shadow", DrawShadow(128, 48));
            AssetDatabase.Refresh();
            ConfigureImports();
            ConfigureGameplayAtlas();
            WireDrinkCatalog();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("SpriteGenerator: wrote sprites to " + OutDir);
        }

        private enum SymbolKind
        {
            Circle, Triangle, Heart, Diamond, Square, Star, Plus, Ring
        }

        private static void Write(string name, Color32[] pixels)
        {
            int w;
            int h;
            InferSize(name, out w, out h);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            var png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            var path = Path.Combine(Application.dataPath, "_Project/Art/Generated/" + name + ".png");
            File.WriteAllBytes(path, png);
        }

        private static void InferSize(string name, out int w, out int h)
        {
            if (name.StartsWith("cup_", StringComparison.Ordinal))
            {
                w = 128;
                h = 256;
                return;
            }

            if (name == "bg_gradient")
            {
                w = 256;
                h = 512;
                return;
            }

            if (name == "counter")
            {
                w = 512;
                h = 64;
                return;
            }

            if (name == "shadow")
            {
                w = 128;
                h = 48;
                return;
            }

            if (name == "glow" || name == TutorialHand || name == "coin" || name.StartsWith("symbol_", StringComparison.Ordinal) ||
                name.StartsWith("liquid_", StringComparison.Ordinal))
            {
                w = name == "glow" || name == TutorialHand ? 128 : 64;
                h = w;
                if (name == "liquid_mid")
                {
                    h = 48;
                }

                return;
            }

            w = 64;
            h = 64;
        }

        private static Color32[] DrawCupBody(int w, int h)
        {
            var px = Clear(w, h);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var u = (x + 0.5f) / w;
                    var v = (y + 0.5f) / h;
                    var d = SdRoundedTrapezoid(u, v, 0.18f, 0.82f, 0.12f, 0.88f, 0.08f);
                    var a = SoftAlpha(d, 0.01f);
                    if (a <= 0f)
                    {
                        continue;
                    }

                    var glass = new Color(0.85f, 0.93f, 0.95f, a * 0.55f);
                    px[y * w + x] = glass;
                }
            }

            return px;
        }

        private static Color32[] DrawCupOutline(int w, int h)
        {
            var px = Clear(w, h);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var u = (x + 0.5f) / w;
                    var v = (y + 0.5f) / h;
                    var d = Mathf.Abs(SdRoundedTrapezoid(u, v, 0.18f, 0.82f, 0.12f, 0.88f, 0.08f)) - 0.012f;
                    var a = SoftAlpha(d, 0.008f);
                    if (a <= 0f)
                    {
                        continue;
                    }

                    px[y * w + x] = new Color(0.25f, 0.18f, 0.12f, a);
                }
            }

            return px;
        }

        private static Color32[] DrawCupHighlight(int w, int h)
        {
            var px = Clear(w, h);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var u = (x + 0.5f) / w;
                    var v = (y + 0.5f) / h;
                    var d = SdEllipse(u - 0.33f, v - 0.55f, 0.06f, 0.28f);
                    var a = SoftAlpha(d, 0.01f) * 0.7f;
                    if (a <= 0f)
                    {
                        continue;
                    }

                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }

            return px;
        }

        private static Color32[] DrawLiquid(int w, int h, bool roundedBottom)
        {
            var px = Clear(w, h);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var u = (x + 0.5f) / w;
                    var v = (y + 0.5f) / h;
                    float d;
                    if (roundedBottom)
                    {
                        d = SdRoundedBox(u - 0.5f, v - 0.5f, 0.42f, 0.42f, 0.2f);
                    }
                    else
                    {
                        d = SdBox(u - 0.5f, v - 0.5f, 0.42f, 0.42f);
                    }

                    var a = SoftAlpha(d, 0.01f);
                    if (a <= 0f)
                    {
                        continue;
                    }

                    px[y * w + x] = new Color(1f, 1f, 1f, a);
                }
            }

            return px;
        }

        private static Color32[] DrawSymbol(int size, SymbolKind kind)
        {
            var px = Clear(size, size);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = (x + 0.5f) / size - 0.5f;
                    var v = (y + 0.5f) / size - 0.5f;
                    var d = SymbolDistance(u, v, kind);
                    var a = SoftAlpha(d, 0.015f);
                    if (a <= 0f)
                    {
                        continue;
                    }

                    px[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            return px;
        }

        private static float SymbolDistance(float u, float v, SymbolKind kind)
        {
            switch (kind)
            {
                case SymbolKind.Circle: return SdCircle(u, v, 0.28f);
                case SymbolKind.Triangle: return SdTriangle(u, v);
                case SymbolKind.Heart: return SdHeart(u, v * 1.05f);
                case SymbolKind.Diamond: return Mathf.Abs(u) + Mathf.Abs(v) - 0.28f;
                case SymbolKind.Square: return SdBox(u, v, 0.24f, 0.24f);
                case SymbolKind.Star: return SdStar(u, v, 5, 0.3f, 0.14f);
                case SymbolKind.Plus: return Mathf.Min(SdBox(u, v, 0.08f, 0.28f), SdBox(u, v, 0.28f, 0.08f));
                case SymbolKind.Ring: return Mathf.Abs(SdCircle(u, v, 0.26f)) - 0.06f;
                default: return 1f;
            }
        }

        private static Color32[] DrawBgGradient(int w, int h)
        {
            var px = new Color32[w * h];
            var top = new Color(1f, 0.96f, 0.89f, 1f);
            var bot = new Color(0.93f, 0.82f, 0.68f, 1f);
            for (var y = 0; y < h; y++)
            {
                var t = (float)y / (h - 1);
                var c = Color.Lerp(bot, top, t);
                for (var x = 0; x < w; x++)
                {
                    // tiny deterministic noise from Seed
                    var n = ((x * 73856093) ^ (y * 19349663) ^ Seed) & 7;
                    var shade = c * (1f - n * 0.002f);
                    shade.a = 1f;
                    px[y * w + x] = shade;
                }
            }

            return px;
        }

        private static Color32[] DrawCounter(int w, int h)
        {
            var px = Clear(w, h);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var v = (y + 0.5f) / h;
                    var wood = Color.Lerp(new Color(0.55f, 0.35f, 0.2f), new Color(0.72f, 0.47f, 0.29f), v);
                    wood.a = 1f;
                    px[y * w + x] = wood;
                }
            }

            return px;
        }

        private static Color32[] DrawCoin(int size)
        {
            var px = Clear(size, size);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = (x + 0.5f) / size - 0.5f;
                    var v = (y + 0.5f) / size - 0.5f;
                    var d = SdCircle(u, v, 0.42f);
                    var a = SoftAlpha(d, 0.015f);
                    if (a <= 0f)
                    {
                        continue;
                    }

                    px[y * size + x] = new Color(0.95f, 0.78f, 0.2f, a);
                }
            }

            return px;
        }

        internal static Sprite EnsureTutorialHand()
        {
            var path = OutDir + "/" + TutorialHand + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null)
            {
                return existing;
            }

            Write(TutorialHand, DrawTutorialHand(128));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            ConfigureImport(path);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color32[] DrawTutorialHand(int size)
        {
            var pixels = Clear(size, size);
            var ink = new Color32(59, 36, 24, 255);
            var cream = new Color32(255, 244, 227, 255);
            var edge = 1f / size;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var point = new Vector2((x + 0.5f) / size, (y + 0.5f) / size);
                    var distance = SdEllipse(point.x - 0.57f, point.y - 0.68f, 0.29f, 0.23f);
                    distance = Mathf.Min(distance, SdCapsule(point, new Vector2(0.37f, 0.15f), new Vector2(0.37f, 0.64f), 0.086f));
                    distance = Mathf.Min(distance, SdCapsule(point, new Vector2(0.54f, 0.42f), new Vector2(0.54f, 0.67f), 0.079f));
                    distance = Mathf.Min(distance, SdCapsule(point, new Vector2(0.68f, 0.46f), new Vector2(0.68f, 0.70f), 0.074f));
                    distance = Mathf.Min(distance, SdCapsule(point, new Vector2(0.79f, 0.51f), new Vector2(0.79f, 0.70f), 0.067f));
                    distance = Mathf.Min(distance, SdCapsule(point, new Vector2(0.20f, 0.53f), new Vector2(0.39f, 0.76f), 0.081f));

                    var fill = Color.Lerp(ink, cream, SoftAlpha(distance + 0.029f, edge));
                    fill.a = SoftAlpha(distance, edge);
                    pixels[y * size + x] = fill;
                }
            }

            return pixels;
        }

        private static float SdCapsule(Vector2 point, Vector2 start, Vector2 end, float radius)
        {
            var segment = end - start;
            var projection = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
            return Vector2.Distance(point, start + projection * segment) - radius;
        }

        private static Color32[] DrawGlow(int size)
        {
            var px = Clear(size, size);
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = (x + 0.5f) / size - 0.5f;
                    var v = (y + 0.5f) / size - 0.5f;
                    var r = Mathf.Sqrt(u * u + v * v);
                    var a = Mathf.Clamp01(1f - r * 2.2f);
                    a *= a;
                    if (a <= 0.01f)
                    {
                        continue;
                    }

                    px[y * size + x] = new Color(1f, 0.95f, 0.7f, a * 0.85f);
                }
            }

            return px;
        }

        private static Color32[] DrawShadow(int w, int h)
        {
            var px = Clear(w, h);
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var u = (x + 0.5f) / w - 0.5f;
                    var v = (y + 0.5f) / h - 0.5f;
                    var d = SdEllipse(u, v, 0.45f, 0.35f);
                    var a = SoftAlpha(d, 0.05f) * 0.35f;
                    if (a <= 0f)
                    {
                        continue;
                    }

                    px[y * w + x] = new Color(0f, 0f, 0f, a);
                }
            }

            return px;
        }

        private static void ConfigureImports()
        {
            var guids = AssetDatabase.FindAssets("t:Texture2D", new[] { OutDir });
            foreach (var guid in guids)
            {
                ConfigureImport(AssetDatabase.GUIDToAssetPath(guid));
            }
        }

        private static void ConfigureImport(string path)
        {
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100f;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        internal static void ConfigureGameplayAtlas()
        {
            const string atlasPath = OutDir + "/Gameplay.spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(atlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, atlasPath);
            }

            var folder = AssetDatabase.LoadAssetAtPath<DefaultAsset>(OutDir);
            SpriteAtlasExtensions.Remove(atlas, atlas.GetPackables());
            SpriteAtlasExtensions.Add(atlas, new UnityEngine.Object[] { folder });

            var packing = atlas.GetPackingSettings();
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            atlas.SetPackingSettings(packing);
            var defaults = atlas.GetPlatformSettings("DefaultTexturePlatform");
            defaults.maxTextureSize = 1024;
            atlas.SetPlatformSettings(defaults);
            EditorUtility.SetDirty(atlas);
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
        }

        private static void WireDrinkCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DrinkCatalog>(DrinkCatalogPath);
            if (catalog == null)
            {
                Debug.LogWarning("DrinkCatalog missing; skip symbol wire.");
                return;
            }

            var names = new[]
            {
                "symbol_circle", "symbol_triangle", "symbol_heart", "symbol_diamond",
                "symbol_square", "symbol_star", "symbol_plus", "symbol_ring"
            };
            var so = new SerializedObject(catalog);
            var drinks = so.FindProperty("_drinks");
            for (var i = 0; i < Mathf.Min(8, drinks.arraySize); i++)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(OutDir + "/" + names[i] + ".png");
                drinks.GetArrayElementAtIndex(i).FindPropertyRelative("symbol").objectReferenceValue = sprite;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static Color32[] Clear(int w, int h)
        {
            var px = new Color32[w * h];
            for (var i = 0; i < px.Length; i++)
            {
                px[i] = new Color32(0, 0, 0, 0);
            }

            return px;
        }

        private static float SoftAlpha(float d, float soft)
        {
            return Mathf.Clamp01(0.5f - d / (soft * 2f));
        }

        private static float SdCircle(float x, float y, float r)
        {
            return Mathf.Sqrt(x * x + y * y) - r;
        }

        private static float SdEllipse(float x, float y, float rx, float ry)
        {
            var nx = x / rx;
            var ny = y / ry;
            return Mathf.Sqrt(nx * nx + ny * ny) - 1f;
        }

        private static float SdBox(float x, float y, float hx, float hy)
        {
            var dx = Mathf.Abs(x) - hx;
            var dy = Mathf.Abs(y) - hy;
            var ox = Mathf.Max(dx, 0f);
            var oy = Mathf.Max(dy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f);
        }

        private static float SdRoundedBox(float x, float y, float hx, float hy, float r)
        {
            return SdBox(x, y, hx - r, hy - r) - r;
        }

        private static float SdRoundedTrapezoid(float u, float v, float leftTop, float rightTop, float leftBot,
            float rightBot, float radius)
        {
            var t = Mathf.Clamp01(v);
            var left = Mathf.Lerp(leftBot, leftTop, t);
            var right = Mathf.Lerp(rightBot, rightTop, t);
            var cx = (left + right) * 0.5f;
            var hw = (right - left) * 0.5f;
            return SdRoundedBox(u - cx, v - 0.5f, hw, 0.38f, radius);
        }

        private static float SdTriangle(float x, float y)
        {
            // Equilateral-ish pointing up in UV
            var p = new Vector2(x, y + 0.05f);
            var d1 = SdSegment(p, new Vector2(0f, 0.28f), new Vector2(-0.28f, -0.22f));
            var d2 = SdSegment(p, new Vector2(-0.28f, -0.22f), new Vector2(0.28f, -0.22f));
            var d3 = SdSegment(p, new Vector2(0.28f, -0.22f), new Vector2(0f, 0.28f));
            var outside = Mathf.Min(d1, Mathf.Min(d2, d3));
            var inside = p.y > -0.22f && p.y < 0.28f &&
                         Mathf.Abs(p.x) < Mathf.Lerp(0.28f, 0f, (p.y + 0.22f) / 0.5f);
            return inside ? -outside : outside;
        }

        private static float SdSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            var pa = p - a;
            var ba = b - a;
            var h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Vector2.Dot(ba, ba));
            return (pa - ba * h).magnitude;
        }

        private static float SdHeart(float x, float y)
        {
            x = Mathf.Abs(x);
            y = -y;
            return Mathf.Sqrt(x * x + y * y) - 0.22f -
                   0.12f * Mathf.Sin(Mathf.Atan2(y, x) * 2f + 0.5f);
        }

        private static float SdStar(float x, float y, int n, float rOuter, float rInner)
        {
            var an = Mathf.Atan2(y, x);
            var r = Mathf.Sqrt(x * x + y * y);
            var sector = Mathf.PI * 2f / n;
            var a = Mathf.Repeat(an + Mathf.PI / 2f, sector) - sector * 0.5f;
            var mix = Mathf.Abs(a) / (sector * 0.5f);
            var rr = Mathf.Lerp(rOuter, rInner, mix);
            return r - rr;
        }
    }
}
