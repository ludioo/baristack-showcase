using Baristack.Editor.Art;
using Baristack.Game.UI;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Setup
{
    internal static class TutorialSetup
    {
        internal static TutorialController Create(Transform parent)
        {
            var root = ProgressionSetup.FullRect(parent, "Tutorial");
            var guide = ProgressionSetup.Rect(root, "Guide");
            guide.anchorMin = new Vector2(0.11f, 0.78f);
            guide.anchorMax = new Vector2(0.89f, 0.78f);
            guide.sizeDelta = new Vector2(0f, 100f);
            var surface = ProgressionSetup.AddImage(guide, UiStyle.Ink, false);
            UiStyle.Skin(surface, "UI/panel", 0.5f);

            var label = BuildScenes.CreateText(guide, "Label", string.Empty, 40, new Vector2(0.04f, 0f),
                new Vector2(0.96f, 1f), TextAnchor.MiddleCenter);
            label.color = Color.white;

            var pointer = ProgressionSetup.Rect(root, "Pointer");
            pointer.sizeDelta = Vector2.zero;
            var hand = ProgressionSetup.Rect(pointer, "Hand");
            hand.pivot = new Vector2(0.37f, 0f);
            hand.sizeDelta = new Vector2(96f, 96f);
            var image = ProgressionSetup.AddImage(hand, Color.white, false);
            image.sprite = SpriteGenerator.EnsureTutorialHand();
            image.preserveAspect = true;

            var overlay = root.gameObject.AddComponent<TutorialController>();
            var settings = new SerializedObject(overlay);
            ProgressionSetup.Set(settings, "_guide", guide);
            ProgressionSetup.Set(settings, "_label", label);
            ProgressionSetup.Set(settings, "_pointer", pointer);
            ProgressionSetup.Set(settings, "_hand", hand);
            settings.ApplyModifiedPropertiesWithoutUndo();

            guide.gameObject.SetActive(false);
            pointer.gameObject.SetActive(false);
            return overlay;
        }
    }
}
