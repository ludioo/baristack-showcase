using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Baristack.Core.Config;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Audio;
using Baristack.Services.Haptics;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Baristack.Tests.PlayMode
{
    public sealed class AudioAccessibilityPlayModeTests
    {
        [UnityTest]
        public IEnumerator Settings_WhilePaused_PersistsPreferencesAndRefreshesTheSameBoard()
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.tutorialStep = 3;
            profile.settings.drinkSymbols = false;
            profile.settings.reduceMotion = true;
            profile.settings.haptics = false;
            store.Save(profile);
            var audio = new RecordingAudio();
            var haptics = new RecordingHaptics();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store, audio, haptics);
            Click(router.MainMenu.transform, "PlayButton");
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            var board = session.Board;
            var view = BoardViewOf(gameplay);
            var glassHighlight = view.Cups[0].Root.Find("Highlight").GetComponent<Image>().sprite;
            Assert.That(glassHighlight.packed, Is.True);
            Assert.That(glassHighlight.packingMode, Is.EqualTo(SpritePackingMode.Rectangle));
            Assert.That(glassHighlight.packingRotation, Is.EqualTo(SpritePackingRotation.None));
            Assert.That(Mathf.Max(glassHighlight.texture.width, glassHighlight.texture.height), Is.LessThanOrEqualTo(1024));
            TestContext.WriteLine($"Gameplay atlas page {glassHighlight.texture.width}x{glassHighlight.texture.height}");

            Tap(view, 0);
            Tap(view, 2);
            yield return Until(() => !session.InputLocked);
            Assert.That(session.Moves, Is.EqualTo(1));
            AssertSymbols(view, session, false);
            EvidenceFrame.Capture("accessibility-symbols-off");

            Click(gameplay.transform, "PauseButton");
            var pause = Panel(router, "PausePanel");
            Click(pause, "Card/SettingsButton");
            var settings = Panel(router, "SettingsPanel");
            var card = (RectTransform)settings.Find("Card");
            Assert.That(card.localScale, Is.EqualTo(Vector3.one));
            Assert.That(settings.GetComponent<CanvasGroup>().alpha, Is.LessThan(1f));
            yield return new WaitForSecondsRealtime(0.24f);
            Assert.That(card.localScale, Is.EqualTo(Vector3.one));
            Assert.That(settings.GetComponent<CanvasGroup>().alpha, Is.EqualTo(1f).Within(0.01f));
            CheckOption(settings, "SoundEffects", UiText.SoundEffects);
            CheckOption(settings, "DrinkSymbols", UiText.DrinkSymbols);
            CheckOption(settings, "ReduceMotion", UiText.ReduceMotion);
            var vibration = settings.Find("Card/Options/Vibration");
#if UNITY_ANDROID && !UNITY_EDITOR
            Assert.That(vibration.gameObject.activeSelf, Is.True);
            CheckOption(settings, "Vibration", UiText.Vibration);
#else
            Assert.That(vibration.gameObject.activeSelf, Is.False);
#endif
            EvidenceFrame.Capture("accessibility-settings");
            yield return EvidenceFrame.Record("01-accessibility-settings", 0.75f);

            var symbols = ToggleOption(settings, "DrinkSymbols");
            var sound = ToggleOption(settings, "SoundEffects");
            Assert.That(symbols.isOn, Is.False);
            Assert.That(sound.isOn, Is.True);
            symbols.OnPointerClick(LeftClick());
            AssertSymbols(view, session, true);
            Assert.That(session.Board, Is.SameAs(board));
            Assert.That(session.Moves, Is.EqualTo(1));
            sound.OnPointerClick(LeftClick());
            Assert.That(audio.Enabled, Is.False);
            var save = store.Load();
            Assert.That(save.settings.sfx, Is.False);
            Assert.That(save.settings.drinkSymbols, Is.True);
            Assert.That(save.settings.reduceMotion, Is.True);
            yield return null;
            EvidenceFrame.Capture("accessibility-settings-muted");
            yield return EvidenceFrame.Record("02-accessibility-preferences", 0.75f);
            Click(settings, "Card/BackButton");
            Click(pause, "Card/ResumeButton");

            Assert.That(session.Board, Is.SameAs(board));
            Assert.That(session.Moves, Is.EqualTo(1));
            AssertSymbols(view, session, true);
            yield return new WaitForSecondsRealtime(0.24f);
            EvidenceFrame.Capture("accessibility-symbols-on");
            yield return EvidenceFrame.Record("03-accessibility-resumed", 0.7f);

            var audibleBeforeInvalid = audio.Audible.Count;
            var restingSource = view.Cups[1].Root.anchoredPosition;
            Tap(view, 1);
            Assert.That(session.SelectedIndex, Is.EqualTo(1));
            var target = view.Cups[2].Root;
            var targetPose = target.anchoredPosition;
            Tap(view, 2);
            var toast = router.transform.parent.Find("Toast/Bubble");
            Assert.That(toast.gameObject.activeInHierarchy, Is.True);
            Assert.That(toast.Find("Label").GetComponent<TMP_Text>().text, Is.EqualTo("Can't pour there."));
            Assert.That(session.Moves, Is.EqualTo(1));
            Assert.That(session.SelectedIndex, Is.EqualTo(1));
            var shakeDeadline = Time.realtimeSinceStartup + 0.14f;
            do
            {
                Assert.That(target.anchoredPosition, Is.EqualTo(targetPose));
                yield return null;
            } while (Time.realtimeSinceStartup < shakeDeadline);

            Assert.That(view.Cups[1].Root.anchoredPosition.y, Is.GreaterThan(restingSource.y));
            Assert.That(audio.Audible.Count, Is.EqualTo(audibleBeforeInvalid));
            Assert.That(haptics.Pulses, Is.Zero);
            EvidenceFrame.Capture("accessibility-muted-invalid");
            yield return EvidenceFrame.Record("04-accessibility-muted-invalid", 0.65f);

            yield return VerifyReducedPour(view, session, 1, 0);
            Assert.That(session.Moves, Is.EqualTo(2));
            Assert.That(session.Board.GetCup(0).IsComplete, Is.True);
            AssertSymbols(view, session, true);
            Assert.That(audio.Audible.Count, Is.EqualTo(audibleBeforeInvalid));
            Assert.That(haptics.Pulses, Is.Zero);
            EvidenceFrame.Capture("accessibility-reduced-pour-complete");
            Tap(view, 2);
            Tap(view, 1);
            yield return EvidenceFrame.Record("05-accessibility-reduced-pour", 0.9f);
            yield return Until(() => router.LevelComplete.IsShown);

            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var reopenedAudio = new RecordingAudio();
            router = Bind(store, reopenedAudio, new RecordingHaptics());
            Assert.That(reopenedAudio.Enabled, Is.False);
            Click(router.MainMenu.transform, "SettingsButton");
            settings = Panel(router, "SettingsPanel");
            Assert.That(ToggleOption(settings, "SoundEffects").isOn, Is.False);
            Assert.That(ToggleOption(settings, "DrinkSymbols").isOn, Is.True);
            Assert.That(ToggleOption(settings, "ReduceMotion").isOn, Is.True);
        }

        [UnityTest]
        public IEnumerator Feedback_EnabledPlayThrough_EmitsEveryMappedCueAndPulsesOnlyOnValidMoves()
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.tutorialStep = 3;
            store.Save(profile);
            var audio = new RecordingAudio();
            var haptics = new RecordingHaptics();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store, audio, haptics);
            Assert.That(audio.Enabled, Is.True);
            var beforeGesture = audio.Unlocks;
            Click(router.MainMenu.transform, "PlayButton");
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            var view = BoardViewOf(gameplay);
            Assert.That(audio.Unlocks, Is.GreaterThan(beforeGesture));
            Assert.That(audio.Audible, Does.Contain(SfxId.Button));
            Assert.That(audio.Audible, Does.Contain(SfxId.PanelOpen));
            AssertSymbols(view, session, true);

            Tap(view, 0);
            Assert.That(audio.Audible, Does.Contain(SfxId.Tap));
            Tap(view, 1);
            Assert.That(audio.Audible, Does.Contain(SfxId.Invalid));
            Assert.That(haptics.Pulses, Is.Zero);
            Tap(view, 2);
            Assert.That(audio.Audible, Does.Contain(SfxId.Pour));
            Assert.That(haptics.Pulses, Is.EqualTo(1));
            yield return Until(() => !session.InputLocked);

            Tap(view, 1);
            Tap(view, 0);
            yield return Until(() => !session.InputLocked);
            Assert.That(audio.Audible, Does.Contain(SfxId.CupComplete));
            Assert.That(haptics.Pulses, Is.EqualTo(3));

            Tap(view, 2);
            Tap(view, 1);
            yield return Until(() => router.LevelComplete.IsShown && audio.Audible.Contains(SfxId.Coin));
            CollectionAssert.AreEquivalent(
                new[] { SfxId.Tap, SfxId.Pour, SfxId.Invalid, SfxId.CupComplete, SfxId.Win, SfxId.Star, SfxId.Coin,
                    SfxId.Button, SfxId.PanelOpen },
                audio.Audible.Distinct());
            Assert.That(audio.Audible.Count(cue => cue == SfxId.Win), Is.EqualTo(1));
            Assert.That(audio.Audible.Count(cue => cue == SfxId.Star), Is.EqualTo(session.Stars));
            Assert.That(audio.Audible.Count(cue => cue == SfxId.Coin), Is.EqualTo(1));
            Assert.That(haptics.Pulses, Is.EqualTo(5));
        }

        private static IEnumerator VerifyReducedPour(BoardView view, LevelSession session, int from, int to)
        {
            var source = view.Cups[from].Root;
            var destination = view.Cups[to].Root.anchoredPosition + Vector2.up * 120f;
            var startTime = Time.realtimeSinceStartup;
            Tap(view, to);
            Assert.That(session.InputLocked, Is.True);
            var origin = source.anchoredPosition;
            var direction = destination - origin;
            var deadline = startTime + 0.45f;
            var sampledMovement = false;
            while (session.InputLocked && Time.realtimeSinceStartup < deadline)
            {
                var point = source.anchoredPosition - origin;
                sampledMovement |= point.sqrMagnitude > 1f;
                var offsetFromLine = Mathf.Abs(direction.x * point.y - direction.y * point.x) / direction.magnitude;
                Assert.That(offsetFromLine, Is.LessThan(1.5f));
                yield return null;
            }

            Assert.That(sampledMovement, Is.True);
            Assert.That(session.InputLocked, Is.False);
            Assert.That(Time.realtimeSinceStartup - startTime, Is.InRange(0.16f, 0.34f));
            Assert.That(source, Is.SameAs(view.Cups[from].Root));
        }

        private static void AssertSymbols(BoardView view, LevelSession session, bool enabled)
        {
            for (var cup = 0; cup < view.Cups.Length; cup++)
            {
                var occupied = session.Board.GetCup(cup).Count;
                for (var layer = 0; layer < session.Board.GetCup(cup).Capacity; layer++)
                {
                    var symbol = view.Cups[cup].Root.Find($"Layers/Layer_{layer}/Symbol").GetComponent<Image>();
                    Assert.That(symbol.enabled, Is.EqualTo(enabled && layer < occupied), $"Cup {cup}, layer {layer}");
                    if (symbol.enabled)
                    {
                        Assert.That(symbol.sprite, Is.Not.Null);
                    }
                }
            }
        }

        private static void CheckOption(Transform settings, string path, string copy)
        {
            var row = settings.Find("Card/Options/" + path);
            var toggle = row.Find("Toggle").GetComponent<Toggle>();
            var rect = ((RectTransform)toggle.transform).rect;
            Assert.That(rect.width, Is.GreaterThanOrEqualTo(120f), copy);
            Assert.That(rect.height, Is.GreaterThanOrEqualTo(120f), copy);
            Assert.That(row.Find("Label").GetComponent<TMP_Text>().text, Is.EqualTo(copy));
            Assert.That(((Image)toggle.graphic).sprite, Is.Not.Null, "The on-state also has an icon.");
        }

        private static ScreenRouter Bind(InMemorySaveStore store, RecordingAudio audio, RecordingHaptics haptics)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(GameConfig.Defaults, audio: audio, haptics: haptics), store));
            router.ShowMainMenu();
            return router;
        }

        private static BoardView BoardViewOf(GameplayPanel gameplay) =>
            gameplay.transform.Find("BoardArea").GetComponent<BoardView>();

        private static Transform Panel(ScreenRouter router, string name) => router.transform.parent.Find(name);

        private static Toggle ToggleOption(Transform settings, string path) =>
            settings.Find("Card/Options/" + path + "/Toggle").GetComponent<Toggle>();

        private static void Click(Transform root, string path)
        {
            var button = root.Find(path).GetComponent<Button>();
            Assert.That(button.IsInteractable(), Is.True, path);
            button.OnPointerClick(LeftClick());
        }

        private static void Tap(BoardView view, int index) => view.Cups[index].OnPointerClick(LeftClick());

        private static PointerEventData LeftClick() =>
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

        private static IEnumerator Until(System.Func<bool> condition)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True);
        }

        private sealed class RecordingAudio : IAudioService
        {
            internal List<SfxId> Audible { get; } = new List<SfxId>();
            internal bool Enabled { get; private set; }
            internal int Unlocks { get; private set; }

            public void Unlock() => Unlocks++;

            public void SetEnabled(bool enabled) => Enabled = enabled;

            public void Play(SfxId cue)
            {
                if (Enabled)
                {
                    Audible.Add(cue);
                }
            }
        }

        private sealed class RecordingHaptics : IHapticsService
        {
            internal int Pulses { get; private set; }

            public void Pulse() => Pulses++;
        }
    }
}
