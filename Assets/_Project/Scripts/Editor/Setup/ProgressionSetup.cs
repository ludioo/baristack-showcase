using Baristack.Game.UI;
using UnityEditor;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class ProgressionSetup
    {
        private static readonly Color Cream = UiStyle.Cream;
        private static readonly Color Latte = UiStyle.Latte;
        private static readonly Color Ink = UiStyle.Ink;
        private static readonly Color Primary = UiStyle.Primary;
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        private static readonly Vector2 Top = new Vector2(0.5f, 1f);

        internal static LevelSelectPanel CreateLevelSelect(Transform parent)
        {
            var root = FullRect(parent, "LevelSelectPanel");
            AddImage(root, Cream, false);
            var back = Action(root, "BackButton", UiText.Back, new Vector2(0f, 1f),
                new Vector2(120f, -92f), new Vector2(144f, 120f), Latte, Ink);
            Label(root, "Title", UiText.Levels, 72, Top, new Vector2(0f, -92f), new Vector2(360f, 100f));
            var coins = EconomySetup.CreateCounter(root, "Balance", new Vector2(0.84f, 0.95f));

            var viewport = FullRect(root, "Viewport");
            viewport.offsetMin = new Vector2(48f, 48f);
            viewport.offsetMax = new Vector2(-48f, -270f);
            AddImage(viewport, Color.clear, true);
            viewport.gameObject.AddComponent<RectMask2D>();

            var content = Rect(viewport, "Levels");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = Vector2.one;
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(200f, 220f);
            grid.spacing = new Vector2(22f, 22f);
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 4;
            var fit = content.gameObject.AddComponent<ContentSizeFitter>();
            fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 90f;

            var tile = CreateTile(root);
            tile.gameObject.SetActive(false);
            var panel = root.gameObject.AddComponent<LevelSelectPanel>();
            var serialized = new SerializedObject(panel);
            Set(serialized, "_back", back);
            Set(serialized, "_coins", coins);
            Set(serialized, "_scroll", scroll);
            Set(serialized, "_template", tile);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return panel;
        }

        internal static LevelCompletePanel CreateLevelComplete(Transform parent)
        {
            var root = FullRect(parent, "LevelCompletePanel");
            AddImage(root, UiStyle.Dim, true);
            var card = FullRect(root, "Card");
            card.anchorMin = new Vector2(0.076f, 0.11f);
            card.anchorMax = new Vector2(0.924f, 0.61f);
            UiStyle.Card(card, Cream);

            Label(card, "Title", UiText.OrderServed, 72, new Vector2(0.5f, 0.88f),
                Vector2.zero, new Vector2(780f, 112f));
            var stars = CreateStars(card, new Vector2(0.5f, 0.69f), 110f, 145f);
            var rating = Label(card, "Rating", string.Empty, 40, new Vector2(0.5f, 0.55f),
                Vector2.zero, new Vector2(650f, 60f));
            var moves = Label(card, "Moves", string.Empty, 40, new Vector2(0.5f, 0.47f),
                Vector2.zero, new Vector2(650f, 60f));

            var reward = Label(card, "Reward", string.Empty, 36, new Vector2(0.36f, 0.402f),
                Vector2.zero, new Vector2(246f, 48f));
            var coins = EconomySetup.CreateCounter(card, "Balance", new Vector2(0.71f, 0.402f));

            var next = Action(card, "NextButton", UiText.Next, new Vector2(0.5f, 0.285f),
                Vector2.zero, new Vector2(520f, 140f), Primary, Color.white);
            var replay = Action(card, "ReplayButton", UiText.Replay, new Vector2(0.5f, 0.105f),
                new Vector2(-140f, 0f), new Vector2(240f, 120f), Latte, Ink);
            var levels = Action(card, "LevelsButton", UiText.Levels, new Vector2(0.5f, 0.105f),
                new Vector2(140f, 0f), new Vector2(240f, 120f), Latte, Ink);

            var panel = root.gameObject.AddComponent<LevelCompletePanel>();
            var serialized = new SerializedObject(panel);
            Set(serialized, "_moves", moves);
            Set(serialized, "_motionTarget", card);
            Set(serialized, "_reward", reward);
            Set(serialized, "_coins", coins);
            Set(serialized, "_rating", rating);
            SetStars(serialized, stars);
            Set(serialized, "_primary", next);
            Set(serialized, "_primaryLabel", next.GetComponentInChildren<TMP_Text>());
            Set(serialized, "_replay", replay);
            Set(serialized, "_levels", levels);
            JuiceSetup.BindReward(serialized, card, coins.transform);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return panel;
        }

        internal static ToastView CreateToast(Transform parent)
        {
            var root = FullRect(parent, "Toast");
            var bubble = Rect(root, "Bubble");
            bubble.anchorMin = new Vector2(0f, 1f);
            bubble.anchorMax = Vector2.one;
            bubble.offsetMin = new Vector2(48f, -258f);
            bubble.offsetMax = new Vector2(-48f, -158f);
            var surface = AddImage(bubble, new Color(Ink.r, Ink.g, Ink.b, 0.9f), false);
            UiStyle.Skin(surface, pixelsPerUnit: 0.4f);
            var label = BuildScenes.CreateText(bubble, "Label", string.Empty, 36,
                new Vector2(0.02f, 0.05f), new Vector2(0.98f, 0.95f), TextAnchor.MiddleCenter);
            label.color = Color.white;
            label.textWrappingMode = TextWrappingModes.Normal;
            var toast = root.gameObject.AddComponent<ToastView>();
            var serialized = new SerializedObject(toast);
            Set(serialized, "_label", label);
            Set(serialized, "_bubble", bubble.gameObject);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            bubble.gameObject.SetActive(false);
            return toast;
        }

        internal static Button Action(Transform parent, string name, string text, Vector2 anchor,
            Vector2 position, Vector2 size, Color background, Color foreground)
        {
            var button = BuildScenes.CreateButton(parent, name, text, anchor, anchor, background);
            Place((RectTransform)button.transform, anchor, position, size);
            var label = button.GetComponentInChildren<TMP_Text>();
            label.color = foreground;
            label.fontSize = 40;
            return button;
        }

        private static LevelTile CreateTile(Transform parent)
        {
            var rect = Rect(parent, "LevelTileTemplate");
            rect.sizeDelta = new Vector2(200f, 220f);
            var image = BuildScenes.CreateButtonSurface(rect, Latte);
            var button = rect.gameObject.AddComponent<FeedbackButton>();
            button.targetGraphic = image;
            UiStyle.ButtonFeedback(button);
            var number = Label(rect, "Number", "1", 52, new Vector2(0.5f, 0.75f),
                Vector2.zero, new Vector2(192f, 65f));
            var state = Label(rect, "State", UiText.Locked, 36, new Vector2(0.5f, 0.20f),
                Vector2.zero, new Vector2(194f, 50f));
            var stars = CreateStars(rect, new Vector2(0.5f, 0.45f), 35f, 48f);

            var locked = Rect(rect, "Lock");
            Place(locked, new Vector2(0.5f, 0.46f), Vector2.zero, new Vector2(58f, 58f));
            var lockIcon = AddImage(locked, Ink, false);
            lockIcon.sprite = UiStyle.Sprite("Icons/lock");
            lockIcon.preserveAspect = true;

            var tile = rect.gameObject.AddComponent<LevelTile>();
            var serialized = new SerializedObject(tile);
            Set(serialized, "_button", button);
            Set(serialized, "_indexLabel", number);
            Set(serialized, "_state", state);
            Set(serialized, "_lock", locked.gameObject);
            SetStars(serialized, stars);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return tile;
        }

        private static Image[] CreateStars(Transform parent, Vector2 anchor, float size, float spacing)
        {
            var stars = new Image[3];
            var sprite = UiStyle.Sprite("UI/star")
                ?? throw new System.InvalidOperationException("Import the Kenney rating star before building scenes.");
            for (var i = 0; i < stars.Length; i++)
            {
                var star = Rect(parent, $"Star{i + 1}");
                Place(star, anchor, new Vector2((i - 1) * spacing, 0f), new Vector2(size, size));
                stars[i] = AddImage(star, Color.white, false);
                stars[i].sprite = sprite;
                stars[i].preserveAspect = true;
            }

            return stars;
        }

        private static TMP_Text Label(Transform parent, string name, string text, int fontSize,
            Vector2 anchor, Vector2 position, Vector2 size)
        {
            var label = BuildScenes.CreateText(parent, name, text, fontSize, anchor, anchor, TextAnchor.MiddleCenter);
            Place((RectTransform)label.transform, anchor, position, size);
            return label;
        }

        internal static RectTransform Rect(Transform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        internal static RectTransform FullRect(Transform parent, string name)
        {
            var rect = Rect(parent, name);
            BuildScenes.StretchFull(rect);
            return rect;
        }

        internal static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = Center;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
        }

        internal static Image AddImage(RectTransform rect, Color color, bool receivesInput)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = receivesInput;
            return image;
        }

        internal static void Set(SerializedObject target, string property, Object value)
        {
            target.FindProperty(property).objectReferenceValue = value;
        }

        private static void SetStars(SerializedObject target, Image[] stars)
        {
            var array = target.FindProperty("_stars");
            array.arraySize = stars.Length;
            for (var i = 0; i < stars.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = stars[i];
            }
        }
    }
}
