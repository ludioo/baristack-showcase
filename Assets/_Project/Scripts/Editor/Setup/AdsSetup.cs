using Baristack.Game.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class AdsSetup
    {
        private static readonly Color Ink = new Color32(59, 36, 24, 255);
        private static readonly Color Cream = new Color32(255, 244, 227, 255);
        private static readonly Color Latte = new Color32(243, 221, 191, 255);
        private static readonly Color Gold = new Color32(242, 179, 61, 255);
        private static readonly Color Dim = new Color32(30, 18, 11, 160);
        private static readonly Color Terracotta = new Color32(184, 69, 42, 255);

        internal static ShopPanel CreateShop(Transform parent)
        {
            var root = ProgressionSetup.FullRect(parent, "ShopPanel");
            ProgressionSetup.AddImage(root, Cream, true);
            var back = Action(root, "Back", UiText.Back, new Vector2(0.14f, 0.93f), 148, Latte, Ink);
            var counter = EconomySetup.CreateCounter(root, "Balance", new Vector2(0.84f, 0.92f));
            Label(root, "Title", UiText.Shop, 72, 0.85f);

            var first = Card(root, "FreeCoins", new Vector2(0.09f, 0.54f), new Vector2(0.91f, 0.75f), Latte);
            Label(first, "Title", UiText.WatchDemo, 50, 0.70f);
            var watch = Action(first, "WatchAd", UiText.FreeCoins(50), new Vector2(0.5f, 0.30f), 440, Gold, Ink);

            var second = Card(root, "RemoveAds", new Vector2(0.09f, 0.28f), new Vector2(0.91f, 0.49f), Latte);
            Label(second, "Title", UiText.RemoveAds, 50, 0.70f);
            var remove = Action(second, "GetDemo", UiText.GetDemo, new Vector2(0.5f, 0.30f), 340, Cream, Ink);
            var owned = ProgressionSetup.Rect(remove.transform, "OwnedCheck");
            owned.anchorMin = owned.anchorMax = new Vector2(0.76f, 0.49f);
            owned.sizeDelta = new Vector2(40, 40);
            var check = ProgressionSetup.AddImage(owned, Ink, false);
            check.sprite = UiStyle.Sprite("Icons/check");
            check.preserveAspect = true;
            owned.gameObject.SetActive(false);
            Label(root, "Footer", UiText.ShopFooter, 36, 0.15f);

            var overlay = ProgressionSetup.FullRect(root, "RemoveAdsConfirm");
            ProgressionSetup.AddImage(overlay, Dim, true);
            var modal = Card(overlay, "Card", new Vector2(0.09f, 0.32f), new Vector2(0.91f, 0.66f), Cream);
            Label(modal, "Title", UiText.RemoveAds, 46, 0.80f);
            Label(modal, "Body", UiText.RemoveAdsConfirm, 39, 0.53f);
            var confirm = Action(modal, "Confirm", UiText.Confirm, new Vector2(0.32f, 0.22f), 230, Terracotta, Color.white);
            var cancel = Action(modal, "Cancel", UiText.Cancel, new Vector2(0.68f, 0.22f), 230, Latte, Ink);
            overlay.gameObject.SetActive(false);

            var panel = root.gameObject.AddComponent<ShopPanel>();
            var values = new SerializedObject(panel);
            ProgressionSetup.Set(values, "_back", back);
            ProgressionSetup.Set(values, "_watch", watch);
            ProgressionSetup.Set(values, "_watchLabel", watch.GetComponentInChildren<TMP_Text>());
            ProgressionSetup.Set(values, "_removeAds", remove);
            ProgressionSetup.Set(values, "_removeAdsLabel", remove.GetComponentInChildren<TMP_Text>());
            ProgressionSetup.Set(values, "_ownedCheck", owned.gameObject);
            ProgressionSetup.Set(values, "_confirmation", overlay.gameObject);
            ProgressionSetup.Set(values, "_confirm", confirm);
            ProgressionSetup.Set(values, "_cancel", cancel);
            ProgressionSetup.Set(values, "_coins", counter);
            values.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return panel;
        }

        internal static DemoAdPanel CreateDemo(Transform parent)
        {
            var root = ProgressionSetup.FullRect(parent, "DemoAdPanel");
            ProgressionSetup.AddImage(root, Dim, true);
            var card = Card(root, "Card", new Vector2(0.09f, 0.24f), new Vector2(0.91f, 0.76f), Cream);
            Label(card, "Title", UiText.DemoAd, 72, 0.84f);
            Label(card, "Body", UiText.DemoAdBody, 42, 0.67f);
            var countdown = Label(card, "Countdown", "3", 128, 0.47f);
            var track = Card(card, "Track", new Vector2(0.18f, 0.33f), new Vector2(0.82f, 0.355f), Latte);
            var fill = Card(track, "Fill", Vector2.zero, Vector2.one, Gold);
            var slider = track.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            slider.fillRect = fill;
            var close = Action(card, "Close", UiText.Close, new Vector2(0.5f, 0.19f), 260, Latte, Ink);

            var panel = root.gameObject.AddComponent<DemoAdPanel>();
            var values = new SerializedObject(panel);
            ProgressionSetup.Set(values, "_countdown", countdown);
            ProgressionSetup.Set(values, "_motionTarget", card);
            ProgressionSetup.Set(values, "_progress", slider);
            ProgressionSetup.Set(values, "_close", close);
            values.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return panel;
        }

        internal static void BindExtraCup(SerializedObject panel, Transform hud)
        {
            var button = BuildScenes.CreateButton(hud, "ExtraCup", UiText.ExtraCup,
                new Vector2(0.59f, 0.13f), new Vector2(0.755f, 0.13f), Latte);
            ((RectTransform)button.transform).sizeDelta = new Vector2(0f, 144f);
            var tone = button.colors;
            tone.disabledColor = new Color32(226, 226, 226, 255);
            button.colors = tone;
            var label = button.GetComponentInChildren<TMP_Text>();
            label.color = Ink;
            label.rectTransform.anchorMin = new Vector2(0.05f, 0.47f);
            label.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);
            var state = BuildScenes.CreateText(button.transform, "State", UiText.Ad, 36,
                new Vector2(0.06f, 0.09f), new Vector2(0.94f, 0.48f), TextAnchor.MiddleCenter);
            var icon = ProgressionSetup.Rect(button.transform, "AdIcon");
            icon.anchorMin = icon.anchorMax = new Vector2(0.31f, 0.285f);
            icon.sizeDelta = new Vector2(32f, 32f);
            var adIcon = ProgressionSetup.AddImage(icon, Ink, false);
            adIcon.sprite = UiStyle.Sprite("Icons/play");
            adIcon.preserveAspect = true;
            ProgressionSetup.Set(panel, "_extraCup", button);
            ProgressionSetup.Set(panel, "_extraCupBadge", state);
            ProgressionSetup.Set(panel, "_extraCupAdIcon", adIcon);
        }

        private static TMP_Text Label(Transform parent, string name, string copy, int size, float y)
        {
            var label = BuildScenes.CreateText(parent, name, copy, size, new Vector2(0.08f, y - 0.10f),
                new Vector2(0.92f, y + 0.10f), TextAnchor.MiddleCenter);
            label.textWrappingMode = TextWrappingModes.Normal;
            return label;
        }

        private static Button Action(Transform parent, string name, string copy, Vector2 anchor, float width,
            Color background, Color foreground)
        {
            return ProgressionSetup.Action(parent, name, copy, anchor, Vector2.zero, new Vector2(width, 120f), background, foreground);
        }

        private static RectTransform Card(Transform parent, string name, Vector2 min, Vector2 max, Color background)
        {
            var rect = ProgressionSetup.Rect(parent, name);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (name == "Fill" || name == "Track")
            {
                ProgressionSetup.AddImage(rect, background, false);
            }
            else
            {
                UiStyle.Card(rect, background);
            }

            return rect;
        }

    }
}
