using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Baristack.Core.Config;
using Baristack.Game.Boot;
using Baristack.Game.Dev;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Ads;
using Baristack.Services.Analytics;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Baristack.Tests.PlayMode
{
    public sealed class AnalyticsPlayModeTests
    {
        [UnityTest]
        public IEnumerator SolveRecordsOneStartAndCompleteWithActualResult()
        {
            var analytics = new FakeAnalytics();
            var store = new InMemorySaveStore();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(GameConfig.Defaults, analytics: analytics), store));
            router.ShowMainMenu();
            Press(router.MainMenu.transform, "PlayButton");
            var session = router.Gameplay.Session;
            session.ApplySolverSolution();
            session.ApplySolverSolution();

            Assert.That(analytics.Recorded.Select(record => record.Name), Is.EqualTo(new[] { "level_start", "level_complete" }));
            var start = analytics.Recorded[0].Parameters.ToDictionary(item => item.Name);
            Assert.That(start["level_index"].Integer, Is.EqualTo(1));
            Assert.That(start["level_id"].Text, Is.EqualTo("L001"));
            Assert.That(start["attempt"].Integer, Is.EqualTo(1));
            var win = analytics.Recorded[1].Parameters.ToDictionary(item => item.Name);
            Assert.That(win.Keys, Is.EquivalentTo(new[]
            {
                "level_index", "moves", "par", "stars", "duration_s", "hints_used", "undos", "extra_cup",
            }));
            Assert.That(win["level_index"].Integer, Is.EqualTo(1));
            Assert.That(win["moves"].Integer, Is.EqualTo(3));
            Assert.That(win["par"].Integer, Is.EqualTo(3));
            Assert.That(win["stars"].Integer, Is.EqualTo(3));
            Assert.That(win["duration_s"].Integer, Is.GreaterThanOrEqualTo(0));
            Assert.That(win["hints_used"].Integer, Is.Zero);
            Assert.That(win["undos"].Integer, Is.Zero);
            Assert.That(win["extra_cup"].Integer, Is.Zero);
        }

        [UnityTest]
        public IEnumerator OverlayShowsCapturedWinAndCanResetWithoutLosingPreferences()
        {
            var store = new InMemorySaveStore();
            var previous = store.Load();
            previous.settings.reduceMotion = true;
            store.Save(previous);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            var services = ServiceFactory.CreateStubs();
            var context = new GameContext(services, store);
            router.BindContext(context);
            router.ShowMainMenu();
            ((MockAdsService)services.Ads).BindDemo(null);
            var overlay = Object.FindFirstObjectByType<DevOverlay>();
            var panel = overlay.transform.Find("Panel");
            var summary = panel.Find("Summary").GetComponent<TMP_Text>();
            var details = panel.Find("Recent/Content/Details").GetComponent<TMP_Text>();
            overlay.Toggle();
            Assert.That(details.text, Does.Contain("No events yet"));
            Assert.That(summary.text, Does.Contain("Config: defaults").And.Contain("Rewarded: unavailable"));
            yield return null;
            EvidenceFrame.Capture("dev-overlay-empty");
            overlay.Toggle();
            router.BindContext(context);

            Press(router.MainMenu.transform, "PlayButton");
            overlay.Toggle();
            Press(panel, "Win");
            Assert.That(router.LevelComplete.isActiveAndEnabled, Is.True);
            Assert.That(details.text, Does.Contain("level_complete").And.Contain("moves=3").And.Contain("stars=3"));
            Assert.That(details.text, Does.Contain("config_label: defaults").And.Contain("hint_cost: 30"));
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(details.rectTransform.rect.height, Is.GreaterThan(400f));
            EvidenceFrame.Capture("dev-overlay");
            overlay.Toggle();
            for (var level = 2; level <= 12; level++)
            {
                services.Analytics.LogEvent(AnalyticsEvents.LevelComplete,
                    new AnalyticsParam(AnalyticsKeys.LevelIndex, level), new AnalyticsParam(AnalyticsKeys.Moves, 8),
                    new AnalyticsParam(AnalyticsKeys.Par, 8), new AnalyticsParam(AnalyticsKeys.Stars, 3),
                    new AnalyticsParam(AnalyticsKeys.Duration, 24), new AnalyticsParam(AnalyticsKeys.HintsUsed, 1),
                    new AnalyticsParam(AnalyticsKeys.Undos, 0), new AnalyticsParam(AnalyticsKeys.ExtraCup, 0));
            }

            overlay.Toggle();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Assert.That(details.text.Split('\n').Count(line => line.StartsWith("level_complete")), Is.EqualTo(10));
            Assert.That(details.text, Does.Not.Contain("level_index=2  ").And.Contain("level_index=3  "));
            var scroll = panel.Find("Recent").GetComponent<ScrollRect>();
            Assert.That(scroll.content.rect.height, Is.GreaterThan(scroll.viewport.rect.height));
            EvidenceFrame.Capture("dev-overlay-full", () => scroll.verticalNormalizedPosition = 1f);
            EvidenceFrame.Capture("dev-overlay-config", () =>
            {
                scroll.verticalNormalizedPosition = 1f;
                var top = scroll.content.anchoredPosition.y;
                scroll.verticalNormalizedPosition = 0f;
                Assert.That(scroll.content.anchoredPosition.y, Is.GreaterThan(top));
            });
            Press(panel, "Close");
            Assert.That(panel.gameObject.activeSelf, Is.False);
            Assert.That(router.LevelComplete.isActiveAndEnabled, Is.True);

            overlay.Toggle();
            Press(panel, "AddCoins");
            Assert.That(store.Load().coins, Is.EqualTo(225));
            Press(panel, "Reset");
            yield return null;
            EvidenceFrame.Capture("dev-reset-confirm");
            Press(panel, "ResetDialog/Card/Cancel");
            Assert.That(store.Load().coins, Is.EqualTo(225));
            Press(panel, "Reset");
            Press(panel, "ResetDialog/Card/Confirm");
            Assert.That(store.Load().coins, Is.EqualTo(100));
            Assert.That(store.Load().settings.reduceMotion, Is.True);
            Assert.That(store.Load().highestUnlockedLevel, Is.EqualTo(1));
            Assert.That(router.MainMenu.isActiveAndEnabled, Is.True);
        }

        [UnityTest]
        public IEnumerator HoldingF1TogglesOnlyOncePerPress()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var overlay = Object.FindFirstObjectByType<DevOverlay>();
            var panel = overlay.transform.Find("Panel").gameObject;
            var restoreInput = EnableInputInBatchmode();
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
                yield return WaitForVisibility(panel, true);
                yield return null;
                Assert.That(panel.activeSelf, Is.True);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
                yield return WaitForVisibility(panel, false);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                restoreInput();
            }
        }

        [UnityTest]
        public IEnumerator AThreeFingerGestureRequiresThreeActiveContactsAndTogglesOnce()
        {
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var panel = Object.FindFirstObjectByType<DevOverlay>().transform.Find("Panel").gameObject;
            var restoreInput = EnableInputInBatchmode();
            var screen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                QueueTouch(screen, 1, UnityEngine.InputSystem.TouchPhase.Began);
                QueueTouch(screen, 2, UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                Assert.That(panel.activeSelf, Is.False);

                QueueTouch(screen, 3, UnityEngine.InputSystem.TouchPhase.Began);
                yield return WaitForVisibility(panel, true);
                yield return null;
                Assert.That(panel.activeSelf, Is.True);

                QueueTouch(screen, 3, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                yield return null;
                QueueTouch(screen, 4, UnityEngine.InputSystem.TouchPhase.Began);
                yield return WaitForVisibility(panel, false);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                restoreInput();
            }
        }

        private static System.Action EnableInputInBatchmode()
        {
            var settings = InputSystem.settings;
            var previousBackground = settings.backgroundBehavior;
            var previousRunInBackground = Application.runInBackground;
#if UNITY_EDITOR
            var previousRouting = settings.editorInputBehaviorInPlayMode;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            Application.runInBackground = true;
            return () =>
            {
                settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                settings.editorInputBehaviorInPlayMode = previousRouting;
#endif
                Application.runInBackground = previousRunInBackground;
            };
        }

        private static void QueueTouch(Touchscreen screen, int id, UnityEngine.InputSystem.TouchPhase phase)
        {
            InputSystem.QueueStateEvent(screen, new TouchState
            {
                touchId = id,
                phase = phase,
                position = new Vector2(4f * id, 4f),
            });
        }

        private static IEnumerator WaitForVisibility(GameObject panel, bool visible)
        {
            var deadline = Time.realtimeSinceStartup + 2f;
            while (panel.activeSelf != visible && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(panel.activeSelf, Is.EqualTo(visible));
        }

        private static void Press(Transform panel, string path) => panel.Find(path).GetComponent<Button>().onClick.Invoke();

        private sealed class FakeAnalytics : IAnalyticsService
        {
            public List<AnalyticsRecord> Recorded { get; } = new List<AnalyticsRecord>();

            public void LogEvent(string name, params AnalyticsParam[] parameters)
                => Recorded.Add(new AnalyticsRecord(name, parameters));
        }
    }
}
