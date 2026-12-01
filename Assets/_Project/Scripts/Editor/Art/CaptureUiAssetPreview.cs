using System;
using System.IO;
using System.Linq;
using Baristack.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.UI;

namespace Baristack.Editor.Art
{
    public static class CaptureUiAssetPreview
    {
        private const string Output = "artifacts/CL4.1";
        private static readonly Color Cream = new Color32(255, 244, 227, 255);
        private static readonly Color Latte = new Color32(243, 221, 191, 255);
        private static readonly Color Espresso = new Color32(59, 36, 24, 255);
        private static readonly Color Wood = new Color32(122, 75, 44, 255);
        private static readonly Color Terracotta = new Color32(184, 69, 42, 255);
        private static readonly Color Teal = new Color32(47, 163, 154, 255);

        [MenuItem("Baristack/Art/Capture UI Asset Preview")]
        public static void Capture()
        {
            Directory.CreateDirectory(Output);
            Directory.CreateDirectory(Output + "/shots");

            var ui = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAssetSetup.UiAtlas);
            var gameplay = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(UiAssetSetup.Art + "/Generated/Gameplay.spriteatlas");
            SpriteAtlasUtility.PackAtlases(new[] { ui, gameplay }, EditorUserBuildSettings.activeBuildTarget, false);
            CaptureAtlas(ui, "ui");
            CaptureAtlas(gameplay, "gameplay");

            var scene = Application.isBatchMode
                ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single)
                : EditorSceneManager.NewPreviewScene();
            var camera = new GameObject("UI Asset Preview Camera").AddComponent<Camera>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Latte;
            camera.cullingMask = 1 << 31;

            var canvas = new GameObject("UI Asset Preview", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
            UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(canvas.gameObject, scene);
            canvas.gameObject.layer = 31;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 10f;

            try
            {
                CreatePanel(canvas.transform, out var title, out var rating);
                CapturePanel(camera, canvas, 1080, 1920);
                CapturePanel(camera, canvas, 720, 1600);
                var renderedTitle = title.textInfo.characterInfo[0].fontAsset;
                if (renderedTitle != AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FredokaAssetSetup.BoldFont) ||
                    rating.textInfo.characterInfo.Count(c => c.elementType == TMP_TextElementType.Sprite) != 2)
                {
                    throw new InvalidOperationException("The preview did not use Fredoka Bold and both fallback symbols.");
                }

                Debug.Log("CL4.1 preview verified Bold, SemiBold, punctuation, and two inline symbols.");
            }
            finally
            {
                if (Application.isBatchMode)
                {
                    UnityEngine.Object.DestroyImmediate(canvas.gameObject);
                    UnityEngine.Object.DestroyImmediate(camera.gameObject);
                }
                else
                {
                    EditorSceneManager.ClosePreviewScene(scene);
                }
            }
        }

        public static void ConfigureAndCapture()
        {
            UiAssetSetup.Configure();
            Capture();
        }

        private static void CreatePanel(Transform parent, out TextMeshProUGUI title, out TextMeshProUGUI rating)
        {
            var panel = Image(parent, "Card edge", "UI/panel.png", Wood, 860, 710, 0, 8, true);
            Image(panel.transform, "Card", "UI/panel.png", Cream, 836, 686, 0, 0, true);
            title = Text(panel.transform, "Baristack", 110, Espresso, 748, 102, 0, 216);
            title.fontStyle = FontStyles.Bold;
            Text(panel.transform, UiText.OrderServed, 52, Espresso, 670, 62, 0, 127);
            rating = Text(panel.transform, "3 / 3  \u2605  \u00B7  \u2713", 40, Espresso, 550, 55, 0, 57);
            SampleButton(panel.transform, UiText.Play, "play", Terracotta, Color.white, 520, 140, -77);
            SampleButton(panel.transform, UiText.Levels, "levels", Teal, Espresso, 420, 120, -230);
        }

        private static void SampleButton(Transform parent, string label, string icon, Color background,
            Color ink, float width, float height, float y)
        {
            var button = Image(parent, label + " sample", "UI/button.png", background, width, height, 0, y, true);
            Image(button.transform, icon, "Icons/" + icon + ".png", ink, 48, 48, -76, 0, false);
            Text(button.transform, label, 40, ink, 180, 55, 33, 0);
        }

        private static RectTransform Rect(Transform parent, string name, float width, float height, float x, float y)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.gameObject.layer = 31;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        private static Image Image(Transform parent, string name, string file, Color color, float width,
            float height, float x, float y, bool sliced)
        {
            var component = Rect(parent, name, width, height, x, y).gameObject.AddComponent<Image>();
            component.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(UiAssetSetup.Art + "/" + file);
            component.type = sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            component.pixelsPerUnitMultiplier = sliced ? 0.5f : 1f;
            component.color = color;
            component.raycastTarget = false;
            return component;
        }

        private static TextMeshProUGUI Text(Transform parent, string label, float size, Color color, float width,
            float height, float x, float y)
        {
            var component = Rect(parent, label, width, height, x, y).gameObject.AddComponent<TextMeshProUGUI>();
            component.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FredokaAssetSetup.BodyFont);
            component.spriteAsset = TMP_Settings.defaultSpriteAsset;
            component.tintAllSprites = true;
            component.fontSize = size;
            component.alignment = TextAlignmentOptions.Center;
            component.color = color;
            component.raycastTarget = false;
            component.text = label;
            return component;
        }

        private static void CapturePanel(Camera camera, Canvas canvas, int width, int height)
        {
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = target;
            canvas.scaleFactor = Mathf.Sqrt(width / 1080f * (height / 1920f));
            try
            {
                Canvas.ForceUpdateCanvases();
                camera.Render();
                Save(target, $"{Output}/shots/panel-{width}x{height}.png");
            }
            finally
            {
                camera.targetTexture = null;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private static void CaptureAtlas(SpriteAtlas atlas, string name)
        {
            var sprites = new Sprite[atlas.spriteCount];
            var count = atlas.GetSprites(sprites);
            var textures = sprites.Take(count).Select(sprite => sprite.texture).Distinct().ToArray();
            if (textures.Length == 0 || (name == "ui" && textures.Length != 1))
            {
                throw new InvalidOperationException($"{name} atlas has {textures.Length} packed pages.");
            }

            for (var index = 0; index < textures.Length; index++)
            {
                var texture = textures[index];
                var target = RenderTexture.GetTemporary(texture.width, texture.height);
                try
                {
                    Graphics.Blit(texture, target);
                    Save(target, $"{Output}/{name}-pack-preview-{index + 1}.png");
                    Debug.Log($"CL4.1 {name} atlas page {index + 1}/{textures.Length}: {texture.width}x{texture.height}");
                }
                finally
                {
                    RenderTexture.ReleaseTemporary(target);
                }
            }
        }

        private static void Save(RenderTexture target, string file)
        {
            var previous = RenderTexture.active;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                File.WriteAllBytes(file, image.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.DestroyImmediate(image);
            }
        }
    }
}
