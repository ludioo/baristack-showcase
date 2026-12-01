using System;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Baristack.Editor.Art
{
    public static class UiAssetSetup
    {
        internal const string Art = "Assets/_Project/Art";
        internal const string UiAtlas = Art + "/Baristack-UI.spriteatlasv2";
        private const string Audio = "Assets/_Project/Audio";

        [MenuItem("Baristack/Art/Configure UI Assets")]
        public static void Configure()
        {
            ConfigureSprites(Art + "/UI", 1024);
            ConfigureSprites(Art + "/Icons", 1024);
            ConfigureSprites(Art + "/Particles", 512);
            ConfigureAudio(Audio + "/Sfx");
            ConfigureAudio(Audio + "/Jingles");
            ConfigureAtlas();
            FredokaAssetSetup.EnsureAssets();
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureSprites(string folder, int maxSize)
        {
            foreach (var path in Directory.GetFiles(folder, "*.png"))
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 100;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.maxTextureSize = maxSize;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.textureCompression = TextureImporterCompression.Compressed;
                var file = Path.GetFileName(path);
                if (folder.EndsWith("/UI", StringComparison.Ordinal) && (file == "button.png" || file == "panel.png"))
                {
                    importer.spriteBorder = new Vector4(16, 16, 16, 16);
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                }

                importer.SetPlatformTextureSettings(AndroidAstc(maxSize));
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureAudio(string folder)
        {
            foreach (var path in Directory.GetFiles(folder, "*.ogg"))
            {
                var importer = (AudioImporter)AssetImporter.GetAtPath(path.Replace('\\', '/'));
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.loadType = AudioClipLoadType.DecompressOnLoad;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                settings.quality = 0.6f;
                importer.SetOverrideSampleSettings("Android", settings);
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureAtlas()
        {
            if (AssetImporter.GetAtPath(UiAtlas) == null)
            {
                var atlas = new SpriteAtlasAsset();
                atlas.Add(new[]
                {
                    AssetDatabase.LoadAssetAtPath<DefaultAsset>(Art + "/UI"),
                    AssetDatabase.LoadAssetAtPath<DefaultAsset>(Art + "/Icons"),
                });
                SpriteAtlasAsset.Save(atlas, UiAtlas);
                AssetDatabase.ImportAsset(UiAtlas, ImportAssetOptions.ForceSynchronousImport);
            }

            var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(UiAtlas);
            importer.packingSettings = new SpriteAtlasPackingSettings
            {
                enableRotation = false,
                enableTightPacking = false,
                padding = 4,
            };
            var defaults = importer.GetPlatformSettings("DefaultTexturePlatform");
            defaults.maxTextureSize = 1024;
            defaults.textureCompression = TextureImporterCompression.Compressed;
            importer.SetPlatformSettings(defaults);
            importer.SetPlatformSettings(AndroidAstc(1024));
            importer.SaveAndReimport();
        }

        private static TextureImporterPlatformSettings AndroidAstc(int maxSize) => new TextureImporterPlatformSettings
        {
            name = "Android",
            overridden = true,
            maxTextureSize = maxSize,
            format = TextureImporterFormat.ASTC_6x6,
        };
    }
}
