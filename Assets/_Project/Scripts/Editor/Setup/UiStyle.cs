using Baristack.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class UiStyle
    {
        internal static readonly Color Cream = new Color32(255, 244, 227, 255);
        internal static readonly Color Latte = new Color32(243, 221, 191, 255);
        internal static readonly Color Ink = new Color32(59, 36, 24, 255);
        internal static readonly Color Muted = new Color32(125, 98, 80, 255);
        internal static readonly Color Wood = new Color32(122, 75, 44, 255);
        internal static readonly Color Primary = new Color32(184, 69, 42, 255);
        internal static readonly Color Accent = new Color32(47, 163, 154, 255);
        internal static readonly Color Gold = new Color32(242, 179, 61, 255);
        internal static readonly Color Danger = new Color32(217, 83, 79, 255);
        internal static readonly Color Dim = new Color32(30, 18, 11, 140);

        private const string Art = "Assets/_Project/Art/";
        private const string TextAssets = "Assets/_Project/Fonts/Fredoka/";

        internal static void Text(TextMeshProUGUI text, string value, int size, TextAnchor align)
        {
            text.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TextAssets + "Fredoka-SDF.asset");
            text.spriteAsset = AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(TextAssets + "Fredoka-Symbols.asset");
            text.text = value;
            text.fontSize = Mathf.Max(36, size);
            text.alignment = align switch
            {
                TextAnchor.UpperLeft => TextAlignmentOptions.TopLeft,
                TextAnchor.MiddleLeft => TextAlignmentOptions.Left,
                TextAnchor.MiddleRight => TextAlignmentOptions.Right,
                _ => TextAlignmentOptions.Center,
            };
            text.color = Ink;
            text.fontStyle = size >= 72 ? FontStyles.Bold : FontStyles.Normal;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.raycastTarget = false;
        }

        internal static Sprite Sprite(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(Art + path + ".png");

        internal static void Skin(Image image, string sprite = "UI/button", float pixelsPerUnit = 0.6f)
        {
            image.sprite = Sprite(sprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = pixelsPerUnit;
        }

        internal static Image Card(RectTransform rect, Color fill)
        {
            var image = ProgressionSetup.AddImage(rect, fill, false);
            Skin(image, "UI/panel", 0.4f);
            var edge = rect.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(Wood.r, Wood.g, Wood.b, 0.3f);
            edge.effectDistance = new Vector2(4f, -4f);
            return image;
        }

        internal static Color LabelOn(Color background)
        {
            var linear = background.linear;
            var luminance = 0.2126f * linear.r + 0.7152f * linear.g + 0.0722f * linear.b;
            return 1.05f / (luminance + 0.05f) >= 4.5f ? Color.white : Ink;
        }

        internal static void ButtonFeedback(Button button)
        {
            var colors = button.colors;
            colors.highlightedColor = new Color(0.99f, 0.99f, 0.99f);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = colors.highlightedColor;
            colors.disabledColor = new Color(0.78f, 0.78f, 0.78f, 0.65f);
            button.colors = colors;
        }

        internal static void Icon(Button button, string sprite, float size)
        {
            var icon = ProgressionSetup.Rect(button.targetGraphic.transform, "Icon");
            icon.anchorMin = icon.anchorMax = new Vector2(0.18f, 0.5f);
            icon.sizeDelta = new Vector2(size, size);
            var label = button.GetComponentInChildren<TMP_Text>();
            var image = ProgressionSetup.AddImage(icon, label.color, false);
            image.sprite = Sprite("Icons/" + sprite);
            image.preserveAspect = true;
            label.rectTransform.anchorMin = new Vector2(0.29f, 0f);
            label.rectTransform.anchorMax = new Vector2(0.97f, 1f);
        }
    }
}
