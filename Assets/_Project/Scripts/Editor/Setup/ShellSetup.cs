using Baristack.Game.UI;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Baristack.Editor.Setup
{
    internal static class ShellSetup
    {
        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        internal static void Bind(Transform parent, ScreenRouter router, SerializedObject references)
        {
            ProgressionSetup.Set(references, "_pause", CreatePause(parent, router));
            ProgressionSetup.Set(references, "_settings", CreateSettings(parent, router));
            ProgressionSetup.Set(references, "_credits", CreateCredits(parent, router));
            ProgressionSetup.Set(references, "_resetDialog", CreateReset(parent));
        }

        private static ShellPanel CreatePause(Transform parent, ScreenRouter router)
        {
            var panel = CreatePanel<ShellPanel>(parent, "PausePanel", 760f, out var card);
            card.anchorMin = new Vector2(card.anchorMin.x, 0.46f);
            card.anchorMax = new Vector2(card.anchorMax.x, 0.46f);
            Header(card, UiText.Pause, router.Resume);
            Action(card, "ResumeButton", UiText.Resume, 0f, -284f, 520f, UiStyle.Primary, router.Resume);
            Action(card, "RestartButton", UiText.Restart, 0f, 122f, 420f, UiStyle.Accent, router.RestartFromPause);
            Action(card, "LevelsButton", UiText.Levels, -126f, -38f, 232f, UiStyle.Latte, router.ShowLevels);
            Action(card, "SettingsButton", UiText.Settings, 126f, -38f, 232f, UiStyle.Latte, router.ShowSettings);
            return panel;
        }

        private static SettingsPanel CreateSettings(Transform parent, ScreenRouter router)
        {
            var panel = CreatePanel<SettingsPanel>(parent, "SettingsPanel", 1304f, out var card);
            Header(card, UiText.Settings, router.GoBack);

            var options = ProgressionSetup.FullRect(card, "Options");
            options.anchorMin = new Vector2(0.08f, 1f);
            options.anchorMax = new Vector2(0.92f, 1f);
            options.offsetMin = new Vector2(0f, -828f);
            options.offsetMax = new Vector2(0f, -188f);
            var layout = options.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.spacing = 8f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            var sound = Option(options, "SoundEffects", UiText.SoundEffects, out _);
            var music = Option(options, "Music", UiText.Music, out var musicRow, UiText.ComingSoon);
            var haptics = Option(options, "Vibration", UiText.Vibration, out var hapticsRow);
            var symbols = Option(options, "DrinkSymbols", UiText.DrinkSymbols, out _);
            var motion = Option(options, "ReduceMotion", UiText.ReduceMotion, out _);
            music.interactable = false;
            musicRow.GetComponent<Image>().color = UiStyle.Cream;
            musicRow.Find("Label").GetComponent<TMP_Text>().color = UiStyle.Muted;

            Action(card, "ResetButton", UiText.ResetProgress, 0f, -314f, 520f, UiStyle.Latte, router.ShowResetProgress);
            Action(card, "CreditsButton", UiText.Credits, 0f, -454f, 520f, UiStyle.Accent, router.ShowCredits);
            var version = BuildScenes.CreateText(card, "Version", UiText.Version(PlayerSettings.bundleVersion), 36,
                new Vector2(0.15f, 0.035f), new Vector2(0.85f, 0.09f), TextAnchor.MiddleCenter);
            version.color = UiStyle.Muted;

            var values = new SerializedObject(panel);
            ProgressionSetup.Set(values, "_sfx", sound);
            ProgressionSetup.Set(values, "_music", music);
            ProgressionSetup.Set(values, "_haptics", haptics);
            ProgressionSetup.Set(values, "_hapticsRow", hapticsRow.gameObject);
            ProgressionSetup.Set(values, "_symbols", symbols);
            ProgressionSetup.Set(values, "_reduceMotion", motion);
            values.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static ShellPanel CreateCredits(Transform parent, ScreenRouter router)
        {
            var panel = CreatePanel<ShellPanel>(parent, "CreditsPanel", 920f, out var card);
            Header(card, UiText.Credits, router.GoBack);

            var notes = BuildScenes.CreateText(card, "Body", UiText.CreditsBody, 36,
                new Vector2(0.12f, 0.26f), new Vector2(0.88f, 0.78f), TextAnchor.UpperLeft);
            notes.textWrappingMode = TextWrappingModes.Normal;
            notes.lineSpacing = 8f;
            Action(card, "WebsiteButton", UiText.Website, 0f, -309f, 520f, UiStyle.Accent,
                router.OpenCreditsWebsite);
            return panel;
        }

        private static ResetProgressPanel CreateReset(Transform parent)
        {
            var panel = CreatePanel<ResetProgressPanel>(parent, "ResetProgressPanel", 500f, out var card);
            BuildScenes.CreateText(card, "Title", UiText.ResetProgress, 72,
                new Vector2(0.07f, 0.70f), new Vector2(0.93f, 0.94f), TextAnchor.MiddleCenter);
            var prompt = BuildScenes.CreateText(card, "Message", UiText.ResetFirstQuestion, 44,
                new Vector2(0.12f, 0.36f), new Vector2(0.88f, 0.73f), TextAnchor.MiddleCenter);
            prompt.textWrappingMode = TextWrappingModes.Normal;
            var cancel = Action(card, "CancelButton", UiText.Cancel, -148f, -137f, 264f, UiStyle.Latte);
            var confirm = Action(card, "ConfirmButton", UiText.Reset, 148f, -137f, 264f, UiStyle.Primary);
            var values = new SerializedObject(panel);
            ProgressionSetup.Set(values, "_message", prompt);
            ProgressionSetup.Set(values, "_confirm", confirm);
            ProgressionSetup.Set(values, "_cancel", cancel);
            values.ApplyModifiedPropertiesWithoutUndo();
            return panel;
        }

        private static T CreatePanel<T>(Transform parent, string name, float height, out RectTransform card) where T : UIPanel
        {
            var root = ProgressionSetup.FullRect(parent, name);
            ProgressionSetup.AddImage(root, UiStyle.Dim, true);
            card = ProgressionSetup.Rect(root, "Card");
            card.anchorMin = new Vector2(0.07f, 0.5f);
            card.anchorMax = new Vector2(0.93f, 0.5f);
            card.sizeDelta = new Vector2(0f, height);
            UiStyle.Card(card, UiStyle.Cream);
            var panel = root.gameObject.AddComponent<T>();
            var values = new SerializedObject(panel);
            ProgressionSetup.Set(values, "_motionTarget", card);
            values.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return panel;
        }

        private static void Header(RectTransform card, string title, UnityAction back)
        {
            var label = BuildScenes.CreateText(card, "Title", title, 72, new Vector2(0.30f, 1f),
                new Vector2(0.90f, 1f), TextAnchor.MiddleLeft);
            label.rectTransform.offsetMin = new Vector2(0f, -156f);
            label.rectTransform.offsetMax = new Vector2(0f, -34f);
            var button = ProgressionSetup.Action(card, "BackButton", UiText.Back, new Vector2(0f, 1f),
                new Vector2(120f, -94f), new Vector2(168f, 120f), UiStyle.Latte, UiStyle.Ink);
            UiStyle.Icon(button, "back", 28f);
            UnityEventTools.AddPersistentListener(button.onClick, back);
        }

        private static Toggle Option(RectTransform parent, string name, string label, out RectTransform row,
            string help = null)
        {
            row = ProgressionSetup.Rect(parent, name);
            row.sizeDelta = new Vector2(0f, 120f);
            var background = ProgressionSetup.AddImage(row, UiStyle.Latte, false);
            UiStyle.Skin(background);
            BuildScenes.CreateText(row, "Label", label, 42, new Vector2(0.055f, help == null ? 0f : 0.40f),
                new Vector2(0.77f, 1f), TextAnchor.MiddleLeft);
            if (help != null)
            {
                var note = BuildScenes.CreateText(row, "Note", help, 36, new Vector2(0.055f, 0.05f),
                    new Vector2(0.77f, 0.48f), TextAnchor.MiddleLeft);
                note.color = UiStyle.Muted;
            }

            var hitArea = ProgressionSetup.FullRect(row, "Toggle");
            ProgressionSetup.AddImage(hitArea, Color.clear, true);
            var box = ProgressionSetup.Rect(hitArea, "Box");
            box.anchorMin = box.anchorMax = new Vector2(0.89f, 0.5f);
            box.sizeDelta = new Vector2(72f, 72f);
            var uncheckedImage = ProgressionSetup.AddImage(box, Color.white, false);
            uncheckedImage.sprite = UiStyle.Sprite("UI/checkbox-off");
            var checkedBox = ProgressionSetup.FullRect(box, "Checked");
            checkedBox.anchorMin = new Vector2(0.16f, 0.16f);
            checkedBox.anchorMax = new Vector2(0.84f, 0.84f);
            var checkedImage = ProgressionSetup.AddImage(checkedBox, UiStyle.Ink, false);
            checkedImage.sprite = UiStyle.Sprite("Icons/check");
            checkedImage.preserveAspect = true;

            var toggle = hitArea.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = uncheckedImage;
            toggle.graphic = checkedImage;
            return toggle;
        }

        private static Button Action(RectTransform parent, string name, string copy, float x, float y,
            float width, Color background, UnityAction action = null)
        {
            var button = ProgressionSetup.Action(parent, name, copy, Center, new Vector2(x, y),
                new Vector2(width, 128f), background, UiStyle.LabelOn(background));
            if (action != null)
            {
                UnityEventTools.AddPersistentListener(button.onClick, action);
            }

            return button;
        }
    }
}
