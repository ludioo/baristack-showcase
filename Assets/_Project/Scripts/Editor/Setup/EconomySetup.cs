using Baristack.Game.UI;
using Baristack.Services.RemoteConfig;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class EconomySetup
    {
        private static readonly Color Ink = new Color32(59, 36, 24, 255);
        private static readonly Color Cream = new Color32(255, 244, 227, 255);
        private static readonly Color Gold = new Color32(242, 179, 61, 255);

        internal static RemoteConfigDefaults EnsureDefaults()
        {
            const string path = "Assets/_Project/Content/RemoteConfigDefaults.asset";
            var asset = AssetDatabase.LoadAssetAtPath<RemoteConfigDefaults>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RemoteConfigDefaults>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        internal static void BindGameplay(SerializedObject panel, Transform hud, Transform board)
        {
            var balance = CreateCounter(hud, "Coins", new Vector2(0.85f, 0.892f));
            var hint = BuildScenes.CreateButton(hud, "HintButton", UiText.Hint, new Vector2(0.412f, 0.13f),
                new Vector2(0.579f, 0.13f), Gold);
            ((RectTransform)hint.transform).sizeDelta = new Vector2(0f, 144f);
            var hintColors = hint.colors;
            hintColors.disabledColor = new Color32(226, 226, 226, 255);
            hint.colors = hintColors;
            var title = hint.GetComponentInChildren<TMP_Text>();
            title.color = Ink;
            title.rectTransform.anchorMin = new Vector2(0.05f, 0.47f);
            title.rectTransform.anchorMax = new Vector2(0.95f, 0.95f);

            var badge = BuildScenes.CreateText(hint.transform, "Cost", string.Empty, 36,
                new Vector2(0.06f, 0.09f), new Vector2(0.94f, 0.48f), TextAnchor.MiddleCenter);
            var badgeCoin = CoinImage(hint.transform, "CostCoin", new Vector2(0.27f, 0.285f), 30f);
            var cue = CreateHintCue(board);
            var dialog = CreateShortage(hud, out var close, out var watch);

            ProgressionSetup.Set(panel, "_coins", balance);
            ProgressionSetup.Set(panel, "_hintButton", hint);
            ProgressionSetup.Set(panel, "_hintBadge", badge);
            ProgressionSetup.Set(panel, "_hintCoin", badgeCoin);
            ProgressionSetup.Set(panel, "_hintCue", cue);
            ProgressionSetup.Set(panel, "_shortage", dialog.gameObject);
            ProgressionSetup.Set(panel, "_shortageClose", close);
            ProgressionSetup.Set(panel, "_shortageWatch", watch);
            ProgressionSetup.Set(panel, "_shortageWatchLabel", watch.GetComponentInChildren<TMP_Text>());
        }

        internal static CoinCounter CreateCounter(Transform parent, string name, Vector2 anchor)
        {
            var root = ProgressionSetup.Rect(parent, name);
            root.anchorMin = root.anchorMax = anchor;
            root.sizeDelta = new Vector2(260f, 58f);
            CoinImage(root, "Coin", new Vector2(0.12f, 0.5f), 46f);
            var amount = BuildScenes.CreateText(root, "Amount", string.Empty, 36,
                new Vector2(0.24f, 0f), Vector2.one, TextAnchor.MiddleLeft);
            var counter = root.gameObject.AddComponent<CoinCounter>();
            var settings = new SerializedObject(counter);
            ProgressionSetup.Set(settings, "_amount", amount);
            settings.ApplyModifiedPropertiesWithoutUndo();
            return counter;
        }

        private static Image CoinImage(Transform parent, string name, Vector2 anchor, float size)
        {
            var rect = ProgressionSetup.Rect(parent, name);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.sizeDelta = new Vector2(size, size);
            var coin = ProgressionSetup.AddImage(rect, Color.white, false);
            coin.sprite = BuildScenes.LoadSprite("coin");
            coin.preserveAspect = true;
            return coin;
        }

        private static HintCue CreateHintCue(Transform parent)
        {
            var root = ProgressionSetup.FullRect(parent, "HintCue");
            var glow = ProgressionSetup.Rect(root, "SourceGlow");
            var glowImage = ProgressionSetup.AddImage(glow, new Color32(242, 179, 61, 245), false);
            glowImage.sprite = BuildScenes.LoadSprite("glow");
            var cue = root.gameObject.AddComponent<HintCue>();
            var settings = new SerializedObject(cue);
            ProgressionSetup.Set(settings, "_glow", glow);
            ProgressionSetup.Set(settings, "_shaft", ArrowPart(root, "Shaft"));
            ProgressionSetup.Set(settings, "_wingA", ArrowPart(root, "WingA"));
            ProgressionSetup.Set(settings, "_wingB", ArrowPart(root, "WingB"));
            settings.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return cue;
        }

        private static RectTransform ArrowPart(Transform parent, string name)
        {
            var part = ProgressionSetup.Rect(parent, name);
            ProgressionSetup.AddImage(part, Ink, false);
            return part;
        }

        private static RectTransform CreateShortage(Transform hud, out Button close, out Button watch)
        {
            var root = ProgressionSetup.FullRect(hud, "CoinShortage");
            ProgressionSetup.AddImage(root, new Color32(30, 18, 11, 140), true);
            var card = ProgressionSetup.Rect(root, "Card");
            card.anchorMin = new Vector2(0.09f, 0.3f);
            card.anchorMax = new Vector2(0.91f, 0.6f);
            card.offsetMin = card.offsetMax = Vector2.zero;
            UiStyle.Card(card, Cream);
            var message = BuildScenes.CreateText(card, "Message", UiText.NeedCoins, 46,
                new Vector2(0.1f, 0.52f), new Vector2(0.9f, 0.86f), TextAnchor.MiddleCenter);
            message.textWrappingMode = TextWrappingModes.Normal;
            watch = ProgressionSetup.Action(card, "WatchAd", UiText.WatchAd(50), new Vector2(0.34f, 0.25f),
                Vector2.zero, new Vector2(350f, 120f), Gold, Ink);
            close = ProgressionSetup.Action(card, "Close", UiText.Close, new Vector2(0.75f, 0.25f),
                Vector2.zero, new Vector2(200f, 120f), Cream, Ink);
            root.gameObject.SetActive(false);
            return root;
        }
    }
}
