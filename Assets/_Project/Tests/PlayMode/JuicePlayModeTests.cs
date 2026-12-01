using System;
using System.Collections;
using System.Collections.Generic;
using Baristack.Core.Config;
using Baristack.Core.Economy;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Audio;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Baristack.Tests.PlayMode
{
    public sealed class JuicePlayModeTests
    {
        [UnityTest]
        public IEnumerator FinalPour_NormalMotion_ShowsTheFullResultInThreeTaps() => VerifyWinJourney(false);

        [UnityTest]
        public IEnumerator FinalPour_ReduceMotion_SkipsLargeEffectsAndKeepsTheThreeTapJourney() => VerifyWinJourney(true);

        [UnityTest]
        public IEnumerator Transitions_PauseRestartReplayAndHide_DropOldEffectsAndPreserveAward()
        {
            var store = StoreFor(1, false);
            var audio = new RecordingAudio();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Play(store, audio);
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            var view = Board(gameplay);
            var sparkle = Particle(view, "CupSparkle");
            var confettiStars = Particle(view, "WinConfettiStars");
            var confettiCircles = Particle(view, "WinConfettiCircles");
            var balance = store.Load().coins;
            yield return Pour(view, session, 0, 2);
            yield return Pour(view, session, 1, 0);
            yield return Until(() => sparkle.particleCount > 0);

            Click(ButtonAt(gameplay.transform, "PauseButton"));
            var pause = router.transform.parent.Find("PausePanel");
            Assert.That(pause.GetComponent<UIPanel>().IsShown, Is.True);
            Assert.That(session.InputLocked, Is.False);
            Assert.That(session.Moves, Is.EqualTo(2));
            AssertNoParticles(sparkle, confettiStars, confettiCircles);
            Assert.That(store.Load().coins, Is.EqualTo(balance));

            Click(ButtonAt(pause, "Card/RestartButton"));
            Click(ButtonAt(gameplay.transform, "RestartDialog/Card/Confirm"));
            Assert.That(session.Moves, Is.Zero);
            Assert.That(session.InputLocked, Is.False);
            Assert.That(store.Load().coins, Is.EqualTo(balance));
            AssertNoParticles(sparkle, confettiStars, confettiCircles);

            yield return Pour(view, session, 0, 2);
            yield return Pour(view, session, 1, 0);
            Tap(view, 2);
            Tap(view, 1);
            var awarded = balance + EconomyRules.WinReward(session.Stars, router.Context.Config);
            Assert.That(store.Load().coins, Is.EqualTo(awarded));
            yield return Until(() => router.LevelComplete.IsShown);
            var flight = router.LevelComplete.transform.Find("Card/CoinFlight");
            Assert.That(FirstVisibleCoin(flight), Is.Not.Null);
            Click(ButtonAt(router.LevelComplete.transform, "Card/ReplayButton"));
            Assert.That(router.LevelComplete.IsShown, Is.False);
            Assert.That(FirstVisibleCoin(flight), Is.Null);
            Assert.That(session.Moves, Is.Zero);
            Assert.That(session.InputLocked, Is.False);
            AssertNoParticles(sparkle, confettiStars, confettiCircles);

            Tap(view, 0);
            Tap(view, 2);
            Assert.That(session.InputLocked, Is.True);
            Click(ButtonAt(gameplay.transform, "MenuButton"));
            yield return new WaitForSecondsRealtime(0.72f);
            Assert.That(session.InputLocked, Is.False);
            Assert.That(audio.Count(SfxId.Win), Is.EqualTo(1));
            Assert.That(audio.Count(SfxId.Coin), Is.Zero);
            Assert.That(store.Load().coins, Is.EqualTo(awarded));
            Assert.That(store.Load().totalLevelsCompleted, Is.EqualTo(1));
            AssertNoParticles(sparkle, confettiStars, confettiCircles);
            Assert.That(FirstVisibleCoin(flight), Is.Null);

            router.ShowGameplay(1);
            Assert.That(session.Moves, Is.Zero);
            Assert.That(session.InputLocked, Is.False);
            Assert.That(view.Cups[2].Root.Find("SelectionGlow").GetComponent<Image>().isActiveAndEnabled, Is.False);
        }

        [UnityTest]
        public IEnumerator IdleGameplay_LevelFour_RemainsSettledDuringProfilerSample()
        {
            var store = StoreFor(4, false);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Play(store, new RecordingAudio());
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            yield return new WaitForSecondsRealtime(0.9f);
            Assert.That(session.Level.Index, Is.EqualTo(4));
            Assert.That(session.SelectedIndex, Is.EqualTo(-1));
            Assert.That(session.InputLocked, Is.False);
            Assert.That(gameplay.CanReceiveInput, Is.True);
#if UNITY_EDITOR
            yield return IdleProfilerEvidence.Capture();
#endif
            Assert.That(session.Moves, Is.Zero);
            Assert.That(gameplay.CanReceiveInput, Is.True);
        }

        private static IEnumerator VerifyWinJourney(bool reduceMotion)
        {
            var store = StoreFor(1, reduceMotion);
            var audio = new RecordingAudio();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Play(store, audio);
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            var view = Board(gameplay);
            var result = router.LevelComplete;
            var sparkle = Particle(view, "CupSparkle");
            var confettiStars = Particle(view, "WinConfettiStars");
            var confettiCircles = Particle(view, "WinConfettiCircles");
            var openingBalance = store.Load().coins;
            var firstTarget = view.Cups[1].Root;

            Tap(view, 0);
            var firstTargetRest = firstTarget.anchoredPosition;
            Tap(view, 1);
            var toast = router.transform.parent.Find("Toast/Bubble");
            Assert.That(toast.gameObject.activeInHierarchy, Is.True);
            if (reduceMotion)
            {
                EvidenceFrame.Capture("juice-reduced-invalid");
                var deadline = Time.realtimeSinceStartup + 0.13f;
                do
                {
                    Assert.That(firstTarget.anchoredPosition, Is.EqualTo(firstTargetRest));
                    yield return null;
                } while (Time.realtimeSinceStartup < deadline);
            }

            Tap(view, 2);
            Assert.That(toast.gameObject.activeInHierarchy, Is.False);
            yield return Until(() => !session.InputLocked);

            Tap(view, 1);
            Tap(view, 0);
            Assert.That(sparkle.particleCount, Is.Zero, "The sparkle waits for the pour to settle.");
            yield return Until(() => !session.InputLocked);
            var complete = view.Cups[0].Root;
            if (reduceMotion)
            {
                AssertNoParticles(sparkle, confettiStars, confettiCircles);
                Assert.That(complete.localScale, Is.EqualTo(Vector3.one));
                EvidenceFrame.Capture("juice-reduced-cup-complete");
            }
            else
            {
                Assert.That(sparkle.main.maxParticles, Is.LessThanOrEqualTo(12));
                yield return Until(() => sparkle.particleCount > 0 && complete.localScale.x > 1.02f);
                Assert.That(sparkle.particleCount, Is.InRange(1, 12));
                EvidenceFrame.Capture("juice-normal-cup-complete");
                yield return Until(() => sparkle.particleCount == 0 && Mathf.Abs(complete.localScale.x - 1f) < 0.01f);
            }

            Assert.That(session.Moves, Is.EqualTo(2), "Start the final three-tap journey with one pour left.");
            var completeRest = complete.anchoredPosition.y;
            var glow = view.Cups[2].Root.Find("SelectionGlow").GetComponent<Image>();
            Assert.That(glow.isActiveAndEnabled, Is.False);
            Tap(view, 2);
            Assert.That(session.SelectedIndex, Is.EqualTo(2));
            Assert.That(glow.isActiveAndEnabled, Is.True);
            Assert.That(glow.raycastTarget, Is.False);
            EvidenceFrame.Capture(reduceMotion ? "juice-reduced-selection" : "juice-normal-selection");
            yield return EvidenceFrame.Record(reduceMotion ? "03-reduced-selection" : "01-normal-selection", 0.55f);

            var recording = view.StartCoroutine(EvidenceFrame.Record(
                reduceMotion ? "04-reduced-win" : "02-normal-win", reduceMotion ? 1.3f : 2.3f));
            Tap(view, 1);
            Assert.That(session.IsWon, Is.True);
            Assert.That(glow.isActiveAndEnabled, Is.False);
            Assert.That(result.IsShown, Is.False);
            var reward = EconomyRules.WinReward(session.Stars, router.Context.Config);
            Assert.That(store.Load().coins, Is.EqualTo(openingBalance + reward));
            Assert.That(store.Load().BestFor(1).bestStars, Is.EqualTo(3));

            if (reduceMotion)
            {
                var deadline = Time.realtimeSinceStartup + 2f;
                while (!result.IsShown && Time.realtimeSinceStartup < deadline)
                {
                    AssertNoParticles(sparkle, confettiStars, confettiCircles);
                    Assert.That(complete.anchoredPosition.y, Is.EqualTo(completeRest));
                    yield return null;
                }
            }
            else
            {
                yield return Until(() => !result.IsShown && complete.anchoredPosition.y > completeRest + 1f
                    && confettiStars.particleCount > 0 && confettiCircles.particleCount > 0);
                EvidenceFrame.Capture("juice-normal-win-wave");
            }

            yield return Until(() => result.IsShown);
            var flight = result.transform.Find("Card/CoinFlight");
            Assert.That(flight.childCount, Is.EqualTo(6));
            var amount = Label(result.transform, "Card/Balance/Amount");
            if (reduceMotion)
            {
                AssertNoParticles(sparkle, confettiStars, confettiCircles);
                Assert.That(FirstVisibleCoin(flight), Is.Null);
                Assert.That(amount.text, Is.EqualTo((openingBalance + reward).ToString()));
            }
            else
            {
                var coin = FirstVisibleCoin(flight);
                Assert.That(coin, Is.Not.Null);
                var before = coin.anchoredPosition;
                var opacity = result.GetComponent<CanvasGroup>();
                yield return Until(() => opacity.alpha > 0.9f && coin.anchoredPosition != before
                    && FirstVisibleCoin(flight) != null);
                EvidenceFrame.Capture("juice-normal-coin-flight");
            }

            yield return Until(() => amount.text == (openingBalance + reward).ToString() && audio.Count(SfxId.Coin) == 1);
            yield return recording;
            Assert.That(FirstVisibleCoin(flight), Is.Null);
            Assert.That(audio.Count(SfxId.CupComplete), Is.EqualTo(2));
            Assert.That(audio.Count(SfxId.Win), Is.EqualTo(1));
            Assert.That(audio.Count(SfxId.Star), Is.EqualTo(session.Stars));
            Assert.That(audio.Count(SfxId.Coin), Is.EqualTo(1));
            Assert.That(Label(result.transform, "Card/Title").text, Is.EqualTo(UiText.OrderServed));
            Assert.That(Label(result.transform, "Card/Rating").text, Is.EqualTo(UiText.Rating(3)));
            Assert.That(Label(result.transform, "Card/Reward").text, Is.EqualTo(UiText.CoinReward(reward)));
            for (var star = 1; star <= session.Stars; star++)
            {
                var image = result.transform.Find($"Card/Star{star}").GetComponent<Image>();
                Assert.That(image.sprite, Is.Not.Null);
                Assert.That(image.isActiveAndEnabled, Is.True);
                Assert.That(image.rectTransform.localScale.x, Is.EqualTo(1f).Within(0.01f));
            }

            var next = ButtonAt(result.transform, "Card/NextButton");
            CheckAction(next, UiText.Next);
            CheckAction(ButtonAt(result.transform, "Card/ReplayButton"), UiText.Replay);
            CheckAction(ButtonAt(result.transform, "Card/LevelsButton"), UiText.Levels);
            EvidenceFrame.Capture(reduceMotion ? "juice-reduced-result" : "juice-normal-result");

            var visual = (RectTransform)next.transform.Find("Visuals");
            var hit = (RectTransform)next.transform;
            var hitSize = hit.rect.size;
            var click = LeftClick();
            next.OnPointerDown(click);
            if (reduceMotion)
            {
                yield return new WaitForSecondsRealtime(0.1f);
                Assert.That(visual.localScale, Is.EqualTo(Vector3.one));
            }
            else
            {
                yield return Until(() => visual.localScale.x < 0.97f, 0.18f);
                EvidenceFrame.Capture("juice-button-press");
            }

            Assert.That(next.GetComponent<Image>().raycastTarget, Is.True);
            Assert.That(hit.rect.size, Is.EqualTo(hitSize));
            var edge = hit.TransformPoint(new Vector3(hit.rect.xMin + 1f, hit.rect.center.y, 0f));
            click.position = RectTransformUtility.WorldToScreenPoint(Camera.main, edge);
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(click, hits);
            Assert.That(hits.Exists(match => match.gameObject == next.gameObject), Is.True,
                "The original edge remains a hit target while the button surface shrinks.");
            next.OnPointerUp(click);
            next.OnPointerClick(click);
            Assert.That(session.Level.Index, Is.EqualTo(2));
            Assert.That(session.Moves, Is.Zero);
            Assert.That(session.InputLocked, Is.False);
            Assert.That(store.Load().coins, Is.EqualTo(openingBalance + reward));
        }

        private static void CheckAction(Button button, string label)
        {
            Assert.That(button.IsInteractable(), Is.True, label);
            Assert.That(button.GetComponentInChildren<TMP_Text>().text, Is.EqualTo(label));
            var hitRect = ((RectTransform)button.transform).rect;
            Assert.That(hitRect.width, Is.GreaterThanOrEqualTo(120f), label);
            Assert.That(hitRect.height, Is.GreaterThanOrEqualTo(120f), label);
        }

        private static IEnumerator Pour(BoardView view, LevelSession session, int source, int target)
        {
            Tap(view, source);
            Tap(view, target);
            yield return Until(() => !session.InputLocked);
        }

        private static void AssertNoParticles(ParticleSystem sparkle, ParticleSystem stars, ParticleSystem circles)
        {
            Assert.That(sparkle.particleCount, Is.Zero);
            Assert.That(stars.particleCount, Is.Zero);
            Assert.That(circles.particleCount, Is.Zero);
        }

        private static RectTransform FirstVisibleCoin(Transform flight)
        {
            for (var i = 0; i < flight.childCount; i++)
            {
                var coin = (RectTransform)flight.GetChild(i);
                if (coin.GetComponent<Image>().isActiveAndEnabled)
                {
                    return coin;
                }
            }

            return null;
        }

        private static InMemorySaveStore StoreFor(int level, bool reduceMotion)
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.tutorialStep = 5;
            profile.settings.reduceMotion = reduceMotion;
            for (var index = 1; index < level; index++)
            {
                profile.RecordWin(index, 3, 3, 30);
            }

            store.Save(profile);
            return store;
        }

        private static ScreenRouter Play(InMemorySaveStore store, RecordingAudio audio)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(GameConfig.Defaults, audio: audio), store));
            router.ShowMainMenu();
            Click(ButtonAt(router.MainMenu.transform, "PlayButton"));
            return router;
        }

        private static BoardView Board(GameplayPanel panel) => panel.transform.Find("BoardArea").GetComponent<BoardView>();

        private static ParticleSystem Particle(BoardView view, string name) => view.transform.Find(name).GetComponent<ParticleSystem>();

        private static TMP_Text Label(Transform panel, string path) => panel.Find(path).GetComponent<TMP_Text>();

        private static Button ButtonAt(Transform panel, string path) => panel.Find(path).GetComponent<Button>();

        private static void Tap(BoardView view, int cup) => view.Cups[cup].OnPointerClick(LeftClick());

        private static void Click(Button button)
        {
            Assert.That(button.IsInteractable(), Is.True, button.name);
            button.OnPointerClick(LeftClick());
        }

        private static PointerEventData LeftClick() =>
            new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };

        private static IEnumerator Until(Func<bool> condition, float timeout = 3f)
        {
            var deadline = Time.realtimeSinceStartup + timeout;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True);
        }

        private sealed class RecordingAudio : IAudioService
        {
            private readonly Dictionary<SfxId, int> _counts = new Dictionary<SfxId, int>();
            private bool _enabled;

            internal int Count(SfxId cue) => _counts.TryGetValue(cue, out var count) ? count : 0;

            public void Unlock()
            {
            }

            public void SetEnabled(bool enabled) => _enabled = enabled;

            public void Play(SfxId cue)
            {
                if (_enabled)
                {
                    _counts[cue] = Count(cue) + 1;
                }
            }
        }
    }
}
