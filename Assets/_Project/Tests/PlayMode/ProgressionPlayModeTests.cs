using System.Collections;
using Baristack.Core.Levels;
using Baristack.Core.Solver;
using Baristack.Game.Gameplay;
using Baristack.Game.Boot;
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
    public sealed class ProgressionPlayModeTests
    {
        [UnityTest]
        public IEnumerator WinningLevelOne_PersistsAndContinueStartsNextOrder()
        {
            var store = new InMemorySaveStore();
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var router = OpenMenu(store);

            Assert.That(ButtonLabel(router.MainMenu, "PlayButton"), Is.EqualTo("Play"));
            Click(router.MainMenu, "PlayButton");
            Assert.That(store.Load().hasStartedLevel, Is.True);
            router.ShowMainMenu();
            Assert.That(ButtonLabel(router.MainMenu, "PlayButton"), Is.EqualTo("Continue · Level 1"));
            Click(router.MainMenu, "PlayButton");
            router.Gameplay.Session.ApplySolverSolution();
            Assert.That(router.LevelComplete.IsShown, Is.True);
            Assert.That(store.Load().highestUnlockedLevel, Is.EqualTo(2));
            Assert.That(store.Load().BestFor(1).bestStars, Is.EqualTo(3));
            Assert.That(router.LevelComplete.transform.Find("Card/Moves").GetComponent<TMP_Text>().text, Is.EqualTo("Moves 3 · Par 3"));

            Click(router.LevelComplete, "Card/ReplayButton");
            Assert.That(router.Gameplay.Session.Level.Index, Is.EqualTo(1));
            Assert.That(router.Gameplay.Session.Moves, Is.Zero);
            router.Gameplay.Session.ApplySolverSolution();
            Click(router.LevelComplete, "Card/LevelsButton");
            Assert.That(router.LevelSelect.isActiveAndEnabled, Is.True);
            Assert.That(router.LevelSelect.transform.Find("Viewport/Levels/Level001/State").GetComponent<TMP_Text>().text, Is.EqualTo("3 / 3 stars"));

            Click(router.LevelSelect, "Viewport/Levels/Level003");
            Assert.That(router.LevelSelect.isActiveAndEnabled, Is.True);
            var toast = router.transform.parent.Find("Toast/Bubble/Label").GetComponent<TMP_Text>();
            Assert.That(toast.text, Is.EqualTo("Finish level 2 first"));
            Click(router.LevelSelect, "Viewport/Levels/Level002");
            Assert.That(router.Gameplay.Session.Level.Index, Is.EqualTo(2));

            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            router = OpenMenu(store);
            Assert.That(ButtonLabel(router.MainMenu, "PlayButton"), Is.EqualTo("Continue · Level 2"));
            Click(router.MainMenu, "PlayButton");
            Assert.That(router.Gameplay.Session.Level.Index, Is.EqualTo(2));
            Assert.That(router.Gameplay.Session.Moves, Is.Zero);
        }

        [UnityTest]
        public IEnumerator FinalOrder_AllDoneReturnsToMenuAndPlayAgainOpensLevels()
        {
            var store = new InMemorySaveStore();
            var save = store.Load();
            save.highestUnlockedLevel = 30;
            save.settings.reduceMotion = true;
            store.Save(save);

            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var router = OpenMenu(store);
            router.ShowGameplay(30);
            router.Gameplay.Session.ApplySolverSolution();

            Assert.That(ButtonLabel(router.LevelComplete, "Card/NextButton"), Is.EqualTo("All done!"));
            Assert.That(store.Load().highestUnlockedLevel, Is.EqualTo(30));
            Click(router.LevelComplete, "Card/NextButton");
            Assert.That(ButtonLabel(router.MainMenu, "PlayButton"), Is.EqualTo("Play again"));
            Click(router.MainMenu, "PlayButton");
            Assert.That(router.LevelSelect.isActiveAndEnabled, Is.True);
            Assert.That(router.LevelSelect.transform.Find("Viewport/Levels").childCount, Is.EqualTo(30));
        }

        [UnityTest]
        public IEnumerator FinalPour_SavesAtWinBeforeCompletionAnimationSettles()
        {
            var store = new InMemorySaveStore();
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;
            var router = OpenMenu(store);
            Click(router.MainMenu, "PlayButton");

            var session = router.Gameplay.Session;
            var moves = BfsSolver.Solve(session.Board, LevelValidator.DefaultMaxNodes).Moves;
            Assert.That(moves.Length, Is.EqualTo(3));
            for (var i = 0; i < moves.Length - 1; i++)
            {
                Assert.That(session.TryApplyMoveDirect(moves[i]), Is.True);
            }

            var board = router.Gameplay.GetComponentInChildren<BoardView>();
            var last = moves[moves.Length - 1];
            board.Cups[last.From].OnPointerClick(null);
            board.Cups[last.To].OnPointerClick(null);
            Assert.That(session.IsWon, Is.True);
            Assert.That(router.LevelComplete.IsShown, Is.False);
            Assert.That(store.Load().highestUnlockedLevel, Is.EqualTo(2));

            var deadline = Time.realtimeSinceStartup + 5f;
            while (!router.LevelComplete.IsShown && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(router.LevelComplete.IsShown, Is.True);
        }

        private static ScreenRouter OpenMenu(InMemorySaveStore store)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(), store));
            router.ShowMainMenu();
            return router;
        }

        private static void Click(UIPanel panel, string path)
        {
            panel.transform.Find(path).GetComponent<Button>().onClick.Invoke();
        }

        private static string ButtonLabel(UIPanel panel, string path)
        {
            return panel.transform.Find(path).GetComponentInChildren<TMP_Text>().text;
        }
    }
}
