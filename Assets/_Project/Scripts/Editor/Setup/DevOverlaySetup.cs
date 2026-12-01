using Baristack.Game.Dev;
using Baristack.Game.UI;
using UnityEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class DevOverlaySetup
    {
        private static readonly Color PanelInk = new Color32(41, 29, 24, 255);
        private static readonly Color Cream = new Color32(255, 244, 227, 255);
        private static readonly Color Slate = new Color32(67, 51, 43, 255);
        private static readonly Color Gold = new Color32(242, 179, 61, 255);

        internal static void Create(Transform parent, ScreenRouter router)
        {
            var controller = ProgressionSetup.FullRect(parent, "DevOverlay");
            var panel = ProgressionSetup.FullRect(controller, "Panel");
            ProgressionSetup.AddImage(panel, PanelInk, true);
            Label(panel, "Title", "Development", 60, new Vector2(0.06f, 0.88f), new Vector2(0.69f, 0.97f));
            var summary = Label(panel, "Summary", string.Empty, 38, new Vector2(0.06f, 0.78f), new Vector2(0.94f, 0.89f));
            var close = Action(panel, "Close", "Close", new Vector2(0.83f, 0.928f), 184, Slate, Cream);

            var viewport = ProgressionSetup.FullRect(panel, "Recent");
            viewport.anchorMin = new Vector2(0.06f, 0.19f);
            viewport.anchorMax = new Vector2(0.94f, 0.77f);
            ProgressionSetup.AddImage(viewport, Slate, true);
            viewport.gameObject.AddComponent<RectMask2D>();
            var content = ProgressionSetup.Rect(viewport, "Content");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var details = BuildScenes.CreateText(content, "Details", string.Empty, 36, Vector2.zero, Vector2.one, TextAnchor.UpperLeft);
            details.color = Cream;
            details.textWrappingMode = TextWrappingModes.Normal;
            details.rectTransform.offsetMin = new Vector2(20f, 0f);
            details.rectTransform.offsetMax = new Vector2(-20f, 0f);
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(20, 20, 18, 18);
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = viewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 46f;

            var win = Action(panel, "Win", "Win level", new Vector2(0.19f, 0.10f), 234, Gold, PanelInk);
            var coins = Action(panel, "AddCoins", "Add 100 coins", new Vector2(0.5f, 0.10f), 270, Slate, Cream);
            var reset = Action(panel, "Reset", "Reset save", new Vector2(0.81f, 0.10f), 234, Slate, Cream);
            var dialog = ProgressionSetup.FullRect(panel, "ResetDialog");
            ProgressionSetup.AddImage(dialog, new Color32(14, 10, 8, 190), true);
            var card = ProgressionSetup.FullRect(dialog, "Card");
            card.anchorMin = new Vector2(0.07f, 0.33f);
            card.anchorMax = new Vector2(0.93f, 0.67f);
            ProgressionSetup.AddImage(card, Slate, false);
            Label(card, "Message", "Reset levels and coins?", 46, new Vector2(0.10f, 0.50f), new Vector2(0.90f, 0.85f));
            var confirm = Action(card, "Confirm", "Reset", new Vector2(0.32f, 0.25f), 220, Gold, PanelInk);
            var cancel = Action(card, "Cancel", "Cancel", new Vector2(0.68f, 0.25f), 220, PanelInk, Cream);
            dialog.gameObject.SetActive(false);

            var overlay = controller.gameObject.AddComponent<DevOverlay>();
            var settings = new SerializedObject(overlay);
            ProgressionSetup.Set(settings, "_panel", panel.gameObject);
            ProgressionSetup.Set(settings, "_router", router);
            ProgressionSetup.Set(settings, "_summary", summary);
            ProgressionSetup.Set(settings, "_details", details);
            ProgressionSetup.Set(settings, "_win", win);
            ProgressionSetup.Set(settings, "_addCoins", coins);
            ProgressionSetup.Set(settings, "_reset", reset);
            ProgressionSetup.Set(settings, "_close", close);
            ProgressionSetup.Set(settings, "_resetDialog", dialog.gameObject);
            ProgressionSetup.Set(settings, "_resetConfirm", confirm);
            ProgressionSetup.Set(settings, "_resetCancel", cancel);
            settings.ApplyModifiedPropertiesWithoutUndo();
            panel.gameObject.SetActive(false);
        }

        private static TMP_Text Label(Transform parent, string name, string copy, int size, Vector2 min, Vector2 max)
        {
            var text = BuildScenes.CreateText(parent, name, copy, size, min, max, TextAnchor.MiddleLeft);
            text.color = Cream;
            return text;
        }

        private static Button Action(Transform parent, string name, string copy, Vector2 anchor, float width,
            Color background, Color foreground)
        {
            return ProgressionSetup.Action(parent, name, copy, anchor, Vector2.zero, new Vector2(width, 120), background, foreground);
        }
    }
}
