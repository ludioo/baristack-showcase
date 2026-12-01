using System.Collections;
using Baristack.Core.Levels;
using Baristack.Core.Puzzle;
using Baristack.Game.Boot;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Baristack.Tests.PlayMode
{
    public sealed class BootToMainMenuTests
    {
        [UnityTest]
        public IEnumerator Boot_LoadsMain_AndShowsMainMenu()
        {
            LogAssert.NoUnexpectedReceived();
            var op = SceneManager.LoadSceneAsync("Boot", LoadSceneMode.Single);
            Assert.That(op, Is.Not.Null);
            yield return op;

            var deadline = Time.realtimeSinceStartup + 10f;
            MainMenuPanel menu = null;
            while (Time.realtimeSinceStartup < deadline)
            {
                menu = Object.FindFirstObjectByType<MainMenuPanel>();
                if (menu != null && menu.IsShown && SceneManager.GetActiveScene().name == "Main")
                {
                    break;
                }

                yield return null;
            }

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo("Main"));
            Assert.That(menu, Is.Not.Null);
            Assert.That(menu.IsShown, Is.True);
        }

        [UnityTest]
        public IEnumerator PlayAndNextLevel_ReachAllTutorials_AndShowSpriteRatings()
        {
            yield return SceneManager.LoadSceneAsync("Main", LoadSceneMode.Single);
            yield return null;

            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(), new InMemorySaveStore()));
            router.ShowMainMenu();
            var play = router.MainMenu.transform.Find("PlayButton").GetComponent<Button>();
            var session = router.Gameplay.Session;
            var complete = router.LevelComplete;
            var card = complete.transform.Find("Card");
            var next = card.Find("NextButton").GetComponent<Button>();
            var levels = card.Find("LevelsButton").GetComponent<Button>();
            play.onClick.Invoke();

            Assert.That(session.Level.Index, Is.EqualTo(1));
            Assert.That(session.TryApplyMoveDirect(new Move(0, 2, 2, DrinkIds.Matcha)), Is.True);
            Assert.That(session.TryApplyMoveDirect(new Move(2, 3, 2, DrinkIds.Matcha)), Is.True);
            session.ApplySolverSolution();
            Assert.That(complete.IsShown, Is.True);
            Assert.That(session.Stars, Is.EqualTo(2));
            var first = card.Find("Star1").GetComponent<Image>();
            var second = card.Find("Star2").GetComponent<Image>();
            var third = card.Find("Star3").GetComponent<Image>();
            Assert.That(first.sprite, Is.Not.Null);
            Assert.That(second.sprite, Is.SameAs(first.sprite));
            Assert.That(third.sprite, Is.SameAs(first.sprite));
            Assert.That(first.color, Is.EqualTo(second.color));
            Assert.That(third.color, Is.Not.EqualTo(first.color));

            for (var level = 2; level <= 3; level++)
            {
                Assert.That(next.gameObject.activeInHierarchy, Is.True);
                next.onClick.Invoke();
                yield return null;

                Assert.That(session.Level.Index, Is.EqualTo(level));
                Assert.That(session.Moves, Is.Zero);
                Assert.That(complete.IsShown, Is.False);
                session.ApplySolverSolution();
                Assert.That(complete.IsShown, Is.True);
                Assert.That(session.Stars, Is.EqualTo(3));
                Assert.That(third.color, Is.EqualTo(first.color));
            }

            Assert.That(next.gameObject.activeInHierarchy, Is.True);
            next.onClick.Invoke();
            yield return null;

            Assert.That(session.Level.Index, Is.EqualTo(4));
            Assert.That(session.Moves, Is.Zero);
            session.ApplySolverSolution();
            Assert.That(complete.IsShown, Is.True);
            levels.onClick.Invoke();
            Assert.That(router.LevelSelect.IsShown, Is.True);
            Assert.That(router.Gameplay.IsShown, Is.False);
            Assert.That(router.Gameplay.CanReceiveInput, Is.False);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(router.Gameplay.gameObject.activeInHierarchy, Is.False);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
