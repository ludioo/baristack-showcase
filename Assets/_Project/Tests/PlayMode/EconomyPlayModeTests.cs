using System.Collections;
using Baristack.Core.Config;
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
    public sealed class EconomyPlayModeTests
    {
        [UnityTest]
        public IEnumerator HintUsesThreeLifetimeUsesThenPersistsPaidHintAndWin()
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.coins = 30;
            store.Save(profile);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenGameplay(store);
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            var board = gameplay.GetComponentInChildren<BoardView>();
            var hint = Button(gameplay, "HintButton");
            var cue = gameplay.transform.Find("BoardArea/HintCue");
            var badge = hint.transform.Find("Cost").GetComponent<TMP_Text>();
            Assert.That(badge.text, Is.EqualTo("Free 3"));
            EvidenceFrame.Capture("free-hint");

            var best = BfsSolver.Solve(session.Board, router.Context.Config.HintNodeCap).Moves[0];
            board.Cups[best.From].OnPointerClick(null);
            Assert.That(session.SelectedIndex, Is.EqualTo(best.From));
            hint.onClick.Invoke();
            Assert.That(badge.text, Is.EqualTo(UiText.FindingHint));
            hint.onClick.Invoke();
            yield return WaitForCue(cue);
            EvidenceFrame.Capture("hint-arrow");
            Assert.That(session.SelectedIndex, Is.EqualTo(-1));
            Assert.That(store.Load().freeHintsLeft, Is.EqualTo(2));
            Assert.That(store.Load().coins, Is.EqualTo(30));
            foreach (var graphic in cue.GetComponentsInChildren<Graphic>())
            {
                Assert.That(graphic.raycastTarget, Is.False);
            }
            board.Cups[best.From].OnPointerClick(null);
            board.Cups[best.To].OnPointerClick(null);
            Assert.That(session.Moves, Is.EqualTo(1), "Hint → source → destination is three taps.");
            Assert.That(cue.gameObject.activeSelf, Is.False);
            yield return WaitForInput(gameplay);

            for (var remaining = 1; remaining >= 0; remaining--)
            {
                hint.onClick.Invoke();
                yield return WaitForCue(cue);
                Assert.That(store.Load().freeHintsLeft, Is.EqualTo(remaining));
                Assert.That(store.Load().coins, Is.EqualTo(30));
                if (remaining == 1)
                {
                    Button(gameplay, "UndoButton").onClick.Invoke();
                }
                else
                {
                    Button(gameplay, "RestartButton").onClick.Invoke();
                    Button(gameplay, "RestartDialog/Card/Confirm").onClick.Invoke();
                }

                Assert.That(cue.gameObject.activeSelf, Is.False);
            }

            Assert.That(badge.text.Trim(), Is.EqualTo("30"));
            EvidenceFrame.Capture("paid-hint");
            hint.onClick.Invoke();
            yield return WaitForCue(cue);
            Assert.That(store.Load().coins, Is.Zero);
            var visibleAt = Time.realtimeSinceStartup;
            Assert.That(cue.gameObject.activeSelf, Is.True);
            while (cue.gameObject.activeSelf && Time.realtimeSinceStartup - visibleAt < 2.7f)
            {
                yield return null;
            }

            Assert.That(Time.realtimeSinceStartup - visibleAt, Is.InRange(1.8f, 2.5f));
            Assert.That(cue.gameObject.activeSelf, Is.False);
            hint.onClick.Invoke();
            var shortage = gameplay.transform.Find("CoinShortage");
            Assert.That(shortage.gameObject.activeSelf, Is.True);
            EvidenceFrame.Capture("coin-shortage");
            Button(gameplay, "CoinShortage/Card/Close").onClick.Invoke();
            Assert.That(shortage.gameObject.activeSelf, Is.False);
            Assert.That(gameplay.Session.Level.Index, Is.EqualTo(1));
            Assert.That(gameplay.Session.Moves, Is.Zero);

            session.ApplySolverSolution();
            Assert.That(store.Load().coins, Is.EqualTo(25));
            Assert.That(store.Load().freeHintsLeft, Is.Zero);
            Assert.That(store.Load().highestUnlockedLevel, Is.EqualTo(2));
            Assert.That(router.LevelComplete.transform.Find("Card/Reward").GetComponent<TMP_Text>().text, Is.EqualTo("+25 coins"));
            Assert.That(gameplay.transform.Find("Coins/Amount").GetComponent<TMP_Text>().text, Is.EqualTo("25"));
            var count = router.LevelComplete.transform.Find("Card/Balance/Amount").GetComponent<TMP_Text>();
            Assert.That(count.text, Is.EqualTo("0"));
            yield return new WaitForSecondsRealtime(0.8f);
            Assert.That(count.text, Is.EqualTo("25"));
            EvidenceFrame.Capture("win-reward");

            session.ApplySolverSolution();
            Assert.That(store.Load().coins, Is.EqualTo(25));
            Button(router.LevelComplete, "Card/ReplayButton").onClick.Invoke();
            session.ApplySolverSolution();
            Assert.That(store.Load().coins, Is.EqualTo(50));
        }

        [UnityTest]
        public IEnumerator CappedAndUnsolvableHintsLeaveWalletIntact()
        {
            var store = new InMemorySaveStore();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenGameplay(store, new GameConfig(hintNodeCap: 1));
            var gameplay = router.Gameplay;
            var hint = Button(gameplay, "HintButton");
            var toast = router.transform.parent.Find("Toast/Bubble/Label").GetComponent<TMP_Text>();
            hint.onClick.Invoke();
            yield return WaitForInput(gameplay);
            Assert.That(toast.text, Is.EqualTo(UiText.HintUnavailable));
            Assert.That(store.Load().coins, Is.EqualTo(100));
            Assert.That(store.Load().freeHintsLeft, Is.EqualTo(3));
            var bubble = (RectTransform)toast.transform.parent;
            var balance = (RectTransform)gameplay.transform.Find("Coins");
            Canvas.ForceUpdateCanvases();
            Assert.That(bubble.TransformPoint(bubble.rect.max).y, Is.LessThan(balance.TransformPoint(balance.rect.min).y));
            EvidenceFrame.Capture("hint-unavailable");

            router.BindContext(new GameContext(ServiceFactory.CreateStubs(), store));
            router.ShowGameplay(1);
            gameplay.Session.Load(new LevelDefinition
            {
                Index = 1,
                Capacity = 4,
                Cups = new[] { new byte[] { 1, 2, 1, 2 }, new byte[] { 2, 1, 2, 1 } },
                Par = 3,
            });
            Assert.That(BfsSolver.Solve(gameplay.Session.Board, 50000).Solvable, Is.False);
            hint.onClick.Invoke();
            yield return WaitForInput(gameplay);
            Assert.That(toast.text, Is.EqualTo(UiText.HintUnavailable));
            Assert.That(store.Load().coins, Is.EqualTo(100));
            Assert.That(store.Load().freeHintsLeft, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator TwoRowHintRemainsDirectionalWithSymbolsDisabled()
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.settings.reduceMotion = true;
            profile.settings.drinkSymbols = false;
            store.Save(profile);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenGameplay(store);
            var gameplay = router.Gameplay;
            gameplay.Session.Load(new LevelDefinition
            {
                Index = 1,
                Capacity = 4,
                Cups = new[]
                {
                    new byte[] { 1, 1, 1, 2 }, new byte[] { 2, 2, 2, 1 }, new byte[] { 3, 3, 3, 4 },
                    new byte[] { 4, 4, 4, 3 }, new byte[] { 5, 5, 5, 6 }, new byte[] { 6, 6, 6, 5 },
                    System.Array.Empty<byte>(), System.Array.Empty<byte>(),
                },
                Par = 9,
            });
            var cue = gameplay.transform.Find("BoardArea/HintCue");
            Button(gameplay, "HintButton").onClick.Invoke();
            yield return WaitForCue(cue);
            Assert.That(cue.Find("SourceGlow").localScale, Is.EqualTo(Vector3.one));
            Assert.That(((RectTransform)cue.Find("WingA")).rect.width, Is.GreaterThan(0));
            Canvas.ForceUpdateCanvases();
            Assert.That(((RectTransform)gameplay.transform.Find("HintButton")).rect.height, Is.GreaterThanOrEqualTo(120));
            Assert.That(((RectTransform)gameplay.transform.Find("CoinShortage/Card/Close")).rect.height,
                Is.GreaterThanOrEqualTo(120));
            EvidenceFrame.Capture("two-row-hint");
        }

        private static ScreenRouter OpenGameplay(InMemorySaveStore store, GameConfig config = null)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(config), store));
            router.ShowMainMenu();
            Button(router.MainMenu, "PlayButton").onClick.Invoke();
            return router;
        }

        private static Button Button(UIPanel panel, string path) => panel.transform.Find(path).GetComponent<Button>();

        private static IEnumerator WaitForCue(Transform cue)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!cue.gameObject.activeSelf && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(cue.gameObject.activeSelf, Is.True);
        }

        private static IEnumerator WaitForInput(GameplayPanel gameplay)
        {
            var hint = Button(gameplay, "HintButton");
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!hint.interactable && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(hint.interactable, Is.True);
        }
    }
}
