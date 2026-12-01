using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.LowLevel;

namespace Baristack.Editor.Art
{
    internal static class FredokaAssetSetup
    {
        internal const string Folder = "Assets/_Project/Fonts/Fredoka/";
        internal const string BodyFont = Folder + "Fredoka-SDF.asset";
        internal const string BoldFont = Folder + "Fredoka-Bold-SDF.asset";
        private const string Symbols = Folder + "Fredoka-Symbols.asset";

        internal static void EnsureAssets()
        {
            var body = EnsureFont(BodyFont, "fredoka-semibold.ttf");
            var bold = EnsureFont(BoldFont, "fredoka-bold.ttf");
            body.fontWeightTable[7] = new TMP_FontWeightPair { regularTypeface = bold };
            EditorUtility.SetDirty(body);

            TMP_Settings.defaultFontAsset = body;
            TMP_Settings.defaultSpriteAsset = EnsureSymbols();
            EditorUtility.SetDirty(TMP_Settings.instance);
        }

        private static TMP_FontAsset EnsureFont(string path, string source)
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null)
            {
                if (existing.atlasTexture != null && existing.material != null)
                {
                    return existing;
                }

                AssetDatabase.DeleteAsset(path);
            }

            var font = AssetDatabase.LoadAssetAtPath<Font>(Folder + source);
            var asset = TMP_FontAsset.CreateFontAsset(font, 56, 6, GlyphRenderMode.SDF, 1024, 512,
                AtlasPopulationMode.Dynamic, false);
            if (asset == null)
            {
                throw new InvalidOperationException("TMP could not open " + source);
            }

            var alphabet = new string(Enumerable.Range(32, 95).Select(code => (char)code).ToArray());
            if (!asset.TryAddCharacters(alphabet + "\u00B7\u00D7\u2013\u2014\u2018\u2019\u201C\u201D\u2022\u2026",
                out var missing, true))
            {
                throw new InvalidOperationException("Missing Fredoka characters: " + missing);
            }

            asset.name = Path.GetFileNameWithoutExtension(path);
            asset.atlasPopulationMode = AtlasPopulationMode.Static;
            var atlasTexture = asset.atlasTexture;
            var material = asset.material;
            atlasTexture.name = asset.name + " Atlas";
            material.name = asset.name + " Material";
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.AddObjectToAsset(atlasTexture, asset);
            AssetDatabase.AddObjectToAsset(material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        private static TMP_SpriteAsset EnsureSymbols()
        {
            var existing = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(Symbols);
            if (existing != null)
            {
                if (existing.spriteSheet != null && existing.material != null)
                {
                    return existing;
                }

                AssetDatabase.DeleteAsset(Symbols);
            }

            // Neither Fredoka nor the bundled Liberation Sans covers these two glyphs.
            const int size = 128;
            var sheet = new Texture2D(2 * size, size, TextureFormat.RGBA32, false)
            {
                name = "Fredoka Symbols Atlas",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            sheet.SetPixels32(new Color32[2 * size * size]);
            var glyphs = new List<TMP_SpriteGlyph>();
            var characters = new List<TMP_SpriteCharacter>();
            AddSymbol("star", UiAssetSetup.Art + "/UI/star.png", 0x2605, 0, sheet, glyphs, characters);
            AddSymbol("check", UiAssetSetup.Art + "/Icons/check.png", 0x2713, 1, sheet, glyphs, characters);
            sheet.Apply(false, true);

            var asset = ScriptableObject.CreateInstance<TMP_SpriteAsset>();
            asset.name = "Fredoka-Symbols";
            var spriteAsset = new SerializedObject(asset);
            spriteAsset.FindProperty("m_Version").stringValue = "1.1.0";
            spriteAsset.ApplyModifiedPropertiesWithoutUndo();
            asset.spriteSheet = sheet;
            asset.spriteGlyphTable.AddRange(glyphs);
            asset.spriteCharacterTable.AddRange(characters);
            asset.material = new Material(Shader.Find("TextMeshPro/Sprite"))
            {
                name = "Fredoka Symbols Material",
                mainTexture = sheet,
            };
            asset.UpdateLookupTables();
            AssetDatabase.CreateAsset(asset, Symbols);
            AssetDatabase.AddObjectToAsset(sheet, asset);
            AssetDatabase.AddObjectToAsset(asset.material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssetIfDirty(asset);
            return asset;
        }

        private static void AddSymbol(string name, string path, uint unicode, int index, Texture2D sheet,
            List<TMP_SpriteGlyph> glyphs, List<TMP_SpriteCharacter> characters)
        {
            var src = new Texture2D(2, 2);
            src.LoadImage(File.ReadAllBytes(path));
            var slotWidth = sheet.width / 2;
            if (src.width > slotWidth || src.height > sheet.height)
            {
                throw new InvalidOperationException(path + " exceeds the inline symbol size");
            }

            var x = index * slotWidth;
            var pixels = src.GetPixels32();
            for (var pixel = 0; pixel < pixels.Length; pixel++)
            {
                pixels[pixel] = new Color32(255, 255, 255, pixels[pixel].a);
            }

            sheet.SetPixels32(x, 0, src.width, src.height, pixels);
            var metrics = new GlyphMetrics(src.width, src.height, 0f, src.height * 0.85f, src.width * 1.08f);
            var glyph = new TMP_SpriteGlyph((uint)index, metrics, new GlyphRect(x, 0, src.width, src.height), 1f, 0);
            glyphs.Add(glyph);
            characters.Add(new TMP_SpriteCharacter(unicode, glyph) { name = name });
            UnityEngine.Object.DestroyImmediate(src);
        }
    }
}
