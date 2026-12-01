using System.Collections;
using System.Linq;
using Baristack.Core.Levels;
using Baristack.Core.Solver;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Baristack.Tests.PlayMode
{
    public sealed class ShellPlayModeTests
    {
        [UnityTest]
        public IEnumerator PauseSettingsAndCreditsPreserveTheAttemptAndPreferences()
        {
            var store = new InMemorySaveStore();
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var router = OpenMenu(store);
            yield return WaitForPanel();
            Assert.That(router.MainMenu.transform.Find("Version").GetComponent<TMP_Text>().text,
                Is.EqualTo(UiText.Version(Application.version)));
            Capture(router, "main-menu");

            Click(router.MainMenu.transform, "LevelsButton");
            yield return WaitForPanel();
            Capture(router, "level-select");
            Click(router.LevelSelect.transform, "Viewport/Levels/Level003");
            Capture(router, "locked-level-toast");
            router.GoBack();

            Click(router.MainMenu.transform, "PlayButton");
            var session = router.Gameplay.Session;
            var board = session.Board;
            var openingMove = BfsSolver.Solve(board, LevelValidator.DefaultMaxNodes).Moves[0];
            var boardView = router.Gameplay.GetComponentInChildren<BoardView>();
            boardView.Cups[openingMove.From].OnPointerClick(null);
            boardView.Cups[openingMove.To].OnPointerClick(null);
            var finishBy = Time.realtimeSinceStartup + 2f;
            while (session.InputLocked && Time.realtimeSinceStartup < finishBy)
            {
                yield return null;
            }

            Assert.That(session.InputLocked, Is.False);
            Assert.That(session.Moves, Is.EqualTo(1));
            Capture(router, "gameplay-hud");
            Capture(router, "safe-area-hud", true);

            Click(router.Gameplay.transform, "PauseButton");
            var pause = Panel(router, "PausePanel");
            Assert.That(pause.gameObject.activeSelf, Is.True);
            Assert.That(router.Gameplay.gameObject.activeSelf, Is.True);
            yield return WaitForPanel();
            Capture(router, "pause");
            Capture(router, "safe-area-pause", true);
            Click(pause, "Card/SettingsButton");
            var settings = Panel(router, "SettingsPanel");
            Assert.That(settings.gameObject.activeSelf, Is.True);
            Assert.That(pause.Find("Card/ResumeButton").GetComponent<Button>().IsInteractable(), Is.False);
            Assert.That(settings.Find("Card/Options/Music/Toggle").GetComponent<Toggle>().interactable, Is.False);
            Assert.That(settings.GetComponentsInChildren<TMP_Text>().Any(label => label.text == "Coming soon"), Is.True);
            yield return WaitForPanel();
            Assert.That(settings.Find("Card/Version").GetComponent<TMP_Text>().text,
                Is.EqualTo(UiText.Version(Application.version)));
            Capture(router, "settings");

            var sound = settings.Find("Card/Options/SoundEffects/Toggle").GetComponent<Toggle>();
            Assert.That(sound.isOn, Is.True);
            sound.isOn = false;
            Assert.That(store.Load().settings.sfx, Is.False);
            yield return WaitForPanel();
            Capture(router, "settings-muted");
            Click(settings, "Card/CreditsButton");
            var credits = Panel(router, "CreditsPanel");
            yield return WaitForPanel();
            Assert.That(credits.gameObject.activeSelf, Is.True);
            Capture(router, "credits");
            router.GoBack();
            yield return WaitForPanel();
            Assert.That(credits.gameObject.activeSelf, Is.False);
            Assert.That(settings.gameObject.activeSelf, Is.True);
            router.GoBack();
            yield return WaitForPanel();
            Assert.That(settings.gameObject.activeSelf, Is.False);
            Assert.That(pause.gameObject.activeSelf, Is.True);

            Click(pause, "Card/ResumeButton");
            Assert.That(session.Board, Is.SameAs(board));
            Assert.That(session.Moves, Is.EqualTo(1));
            router.GoBack();
            Assert.That(pause.gameObject.activeSelf, Is.True);
            router.GoBack();
            yield return WaitForPanel();
            Assert.That(pause.gameObject.activeSelf, Is.False);
            Assert.That(session.Moves, Is.EqualTo(1));

            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            router = OpenMenu(store);
            Click(router.MainMenu.transform, "SettingsButton");
            Assert.That(Panel(router, "SettingsPanel").Find("Card/Options/SoundEffects/Toggle").GetComponent<Toggle>().isOn, Is.False);
        }

        [UnityTest]
        public IEnumerator BothResetStagesAllowCancelAndConfirmedResetKeepsPreferences()
        {
            var store = new InMemorySaveStore();
            var save = store.Load();
            save.RecordWin(1, 3, 3, 30);
            save.coins = 187;
            save.tutorialStep = 3;
            save.settings.sfx = false;
            save.settings.reduceMotion = true;
            store.Save(save);

            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var router = OpenMenu(store);
            Click(router.MainMenu.transform, "SettingsButton");
            var settings = Panel(router, "SettingsPanel");
            var dialog = Panel(router, "ResetProgressPanel");
            var message = dialog.Find("Card/Message").GetComponent<TMP_Text>();

            Click(settings, "Card/ResetButton");
            Assert.That(message.text, Is.EqualTo("Reset all levels and coins?"));
            Assert.That(settings.Find("Card/ResetButton").GetComponent<Button>().IsInteractable(), Is.False);
            yield return WaitForPanel();
            Capture(router, "reset-first");
            Click(dialog, "Card/CancelButton");
            Assert.That(store.Load().coins, Is.EqualTo(187));
            Assert.That(settings.Find("Card/ResetButton").GetComponent<Button>().IsInteractable(), Is.True);

            Click(settings, "Card/ResetButton");
            Click(dialog, "Card/ConfirmButton");
            Assert.That(message.text, Is.EqualTo("Are you really sure?"));
            yield return WaitForPanel();
            Capture(router, "safe-area-reset-second", true);
            Click(dialog, "Card/CancelButton");
            Assert.That(store.Load().tutorialStep, Is.EqualTo(3));
            Assert.That(store.Load().highestUnlockedLevel, Is.EqualTo(2));

            Click(settings, "Card/ResetButton");
            Click(dialog, "Card/ConfirmButton");
            Click(dialog, "Card/ConfirmButton");
            Assert.That(store.Load().coins, Is.EqualTo(187));
            yield return WaitForPanel();
            Click(dialog, "Card/ConfirmButton");
            var fresh = store.Load();
            Assert.That(fresh.highestUnlockedLevel, Is.EqualTo(1));
            Assert.That(fresh.coins, Is.EqualTo(router.Context.Config.StartingCoins));
            Assert.That(fresh.tutorialStep, Is.Zero);
            Assert.That(fresh.settings.sfx, Is.False);
            Assert.That(fresh.settings.reduceMotion, Is.True);
            yield return WaitForPanel();
            Assert.That(router.MainMenu.gameObject.activeSelf, Is.True);
            Assert.That(dialog.gameObject.activeSelf, Is.False);
        }

        private static ScreenRouter OpenMenu(InMemorySaveStore store)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(), store));
            router.ShowMainMenu();
            return router;
        }

        private static Transform Panel(ScreenRouter router, string name) =>
            router.transform.parent.GetComponentsInChildren<UIPanel>(true).Single(panel => panel.name == name).transform;

        private static void Click(Transform root, string path)
        {
            var button = root.Find(path).GetComponent<Button>();
            Assert.That(button.IsInteractable(), Is.True, path);
            button.onClick.Invoke();
        }

        private static WaitForSecondsRealtime WaitForPanel() => new WaitForSecondsRealtime(0.25f);

        private static void Capture(ScreenRouter router, string state, bool inset = false)
        {
            var safe = (RectTransform)router.transform.parent;
            var min = safe.anchorMin;
            var max = safe.anchorMax;
            try
            {
                EvidenceFrame.Capture(state, inset ? () =>
                {
                    safe.anchorMin = new Vector2(0.025f, 0.04f);
                    safe.anchorMax = new Vector2(0.975f, 0.95f);
                    Canvas.ForceUpdateCanvases();
                } : null, extended: true);
            }
            finally
            {
                safe.anchorMin = min;
                safe.anchorMax = max;
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
