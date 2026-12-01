using System.Collections;
using System.Linq;
using Baristack.Core.Config;
using Baristack.Core.Puzzle;
using Baristack.Core.Solver;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Analytics;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Baristack.Tests.PlayMode
{
    public sealed class TutorialPlayModeTests
    {
        [UnityTest]
        public IEnumerator TapPourGuide_RealTapsAndFirstCompletedCup_PersistSuccessfulMilestonesOnce()
        {
            var store = StoreFor(1);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenLevel(store, 1);
            var gameplay = router.Gameplay;
            var tutorial = Tutorial(gameplay);
            var board = gameplay.transform.Find("BoardArea").GetComponent<BoardView>();
            var session = gameplay.Session;
            yield return WaitForPanel();

            AssertGuide(tutorial, UiText.TutorialTapCup);
            AssertPointerTargets(tutorial, board.Cups[0].Root);
            Assert.That(tutorial.GetComponentsInChildren<Graphic>(true).All(graphic => !graphic.raycastTarget), Is.True);
            Capture(tutorial, "tutorial-source");
            yield return EvidenceFrame.Record("01-source", 0.9f, tutorial.LayoutPointer);

            session.OnCupTapped(0);
            AssertGuide(tutorial, UiText.TutorialTapTarget);
            AssertPointerTargets(tutorial, board.Cups[2].Root);
            Assert.That(store.Load().tutorialStep, Is.EqualTo(1));
            Capture(tutorial, "tutorial-target");
            yield return EvidenceFrame.Record("02-target", 0.9f, tutorial.LayoutPointer);

            session.OnCupTapped(2);
            AssertGuide(tutorial, UiText.TutorialGoal, false);
            Assert.That(store.Load().tutorialStep, Is.EqualTo(2));
            yield return EvidenceFrame.Record("03-pour-goal", 1.1f, tutorial.LayoutPointer);
            yield return Until(() => !session.InputLocked);
            Capture(tutorial, "tutorial-goal");

            session.OnCupTapped(1);
            session.OnCupTapped(0);
            Assert.That(session.Board.GetCup(0).IsComplete, Is.True);
            AssertHidden(tutorial);
            Assert.That(store.Load().tutorialStep, Is.EqualTo(3));
            AssertSteps(router, 1, 2, 3);

            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            router = OpenLevel(store, 1);
            Assert.That(router.Gameplay.Session.Moves, Is.Zero);
            AssertHidden(Tutorial(router.Gameplay));
            AssertSteps(router);
        }

        [UnityTest]
        public IEnumerator TapPourGuide_RejectedFirstInputs_KeepTheCurrentPrompt()
        {
            var store = StoreFor(1);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenLevel(store, 1);
            var gameplay = router.Gameplay;
            var tutorial = Tutorial(gameplay);
            var session = gameplay.Session;

            session.OnCupTapped(2);
            AssertGuide(tutorial, UiText.TutorialTapCup);
            Assert.That(store.Load().tutorialStep, Is.Zero);
            session.OnCupTapped(0);
            session.OnCupTapped(1);
            AssertGuide(tutorial, UiText.TutorialTapTarget);
            Assert.That(store.Load().tutorialStep, Is.EqualTo(1));
            Assert.That(session.Moves, Is.Zero);
        }

        [UnityTest]
        public IEnumerator UndoGuide_RequiresRejectedPourWithUndoAvailable_AndUsesRealUndoControl()
        {
            var store = StoreFor(2);
            var profile = store.Load();
            profile.settings.reduceMotion = true;
            store.Save(profile);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenLevel(store, 2);
            var gameplay = router.Gameplay;
            var tutorial = Tutorial(gameplay);
            var session = gameplay.Session;
            var undo = gameplay.transform.Find("UndoButton").GetComponent<Button>();
            var before = session.Board.Clone();
            yield return WaitForPanel();

            session.OnCupTapped(0);
            session.OnCupTapped(1);
            Assert.That(undo.interactable, Is.False);
            AssertHidden(tutorial);
            Assert.That(store.Load().tutorialStep, Is.Zero);
            session.OnCupTapped(0);
            session.OnCupTapped(0);
            session.OnCupTapped(4);
            yield return Until(() => !session.InputLocked);
            AssertHidden(tutorial);

            session.OnCupTapped(1);
            session.OnCupTapped(2);
            Assert.That(undo.interactable, Is.True);
            Assert.That(((RectTransform)undo.transform).rect.width, Is.GreaterThanOrEqualTo(120f));
            Assert.That(((RectTransform)undo.transform).rect.height, Is.GreaterThanOrEqualTo(120f));
            AssertGuide(tutorial, UiText.TutorialUndo);
            AssertPointerTargets(tutorial, (RectTransform)undo.transform);
            var hand = (RectTransform)tutorial.transform.Find("Pointer/Hand");
            var pose = hand.anchoredPosition;
            yield return new WaitForSecondsRealtime(0.36f);
            Assert.That(hand.anchoredPosition, Is.EqualTo(pose));
            Capture(tutorial, "tutorial-undo-static");
            yield return EvidenceFrame.Record("04-undo", 1.0f, tutorial.LayoutPointer);
            undo.onClick.Invoke();

            Assert.That(session.Moves, Is.Zero);
            for (var i = 0; i < before.CupCount; i++)
            {
                Assert.That(session.Board.GetCup(i).LayersEqual(before.GetCup(i)), Is.True);
            }

            AssertHidden(tutorial);
            Assert.That(store.Load().tutorialStep, Is.EqualTo(4));
            AssertSteps(router, 4);
        }

        [UnityTest]
        public IEnumerator LegacySave_CompletedLevelSkipsGuide_AndUndoLessonIsOptional()
        {
            var store = StoreFor(2);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenLevel(store, 1);
            AssertHidden(Tutorial(router.Gameplay));
            router.ShowGameplay(2);
            router.Gameplay.Session.ApplySolverSolution();
            Assert.That(router.LevelComplete.IsShown, Is.True);
            Assert.That(store.Load().tutorialStep, Is.Zero);
            router.ShowGameplay(2);
            AssertHidden(Tutorial(router.Gameplay));
            AssertSteps(router);
            yield return null;
        }

        [UnityTest]
        public IEnumerator HintGuide_CappedSolveKeepsGrant_ThenExhaustedAllowanceGetsOneFreeHint()
        {
            var store = StoreFor(3, 0);
            var profile = store.Load();
            profile.coins = 0;
            store.Save(profile);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenLevel(store, 3, new GameConfig(hintNodeCap: 1));
            var gameplay = router.Gameplay;
            var tutorial = Tutorial(gameplay);
            var hint = gameplay.transform.Find("HintButton").GetComponent<Button>();
            var badge = hint.transform.Find("Cost").GetComponent<TMP_Text>();
            yield return WaitForPanel();

            AssertGuide(tutorial, UiText.TutorialHint);
            Assert.That(badge.text, Is.EqualTo(UiText.FreeHint(1)));
            Assert.That(((RectTransform)hint.transform).rect.width, Is.GreaterThanOrEqualTo(120f));
            Assert.That(((RectTransform)hint.transform).rect.height, Is.GreaterThanOrEqualTo(120f));
            AssertPointerTargets(tutorial, (RectTransform)hint.transform);
            Capture(tutorial, "tutorial-hint-free");
            yield return EvidenceFrame.Record("05-hint", 1.0f, tutorial.LayoutPointer);
            hint.onClick.Invoke();
            yield return Until(() => hint.interactable);
            AssertGuide(tutorial, UiText.TutorialHint);
            Assert.That(badge.text, Is.EqualTo(UiText.FreeHint(1)));
            Assert.That(store.Load().tutorialStep, Is.Zero);
            Assert.That(store.Load().coins, Is.Zero);
            Assert.That(store.Load().freeHintsLeft, Is.Zero);
            AssertSteps(router);
            Capture(tutorial, "tutorial-hint-unavailable");

            router = OpenLevel(store, 3);
            var cue = gameplay.transform.Find("BoardArea/HintCue");
            hint.onClick.Invoke();
            hint.onClick.Invoke();
            yield return Until(() => cue.gameObject.activeSelf);
            AssertHidden(tutorial);
            Assert.That(store.Load().coins, Is.Zero);
            Assert.That(store.Load().freeHintsLeft, Is.Zero);
            Assert.That(store.Load().tutorialStep, Is.EqualTo(5));
            Assert.That(badge.text, Is.EqualTo(router.Context.Config.HintCost.ToString()));
            AssertSteps(router, 5);
            AssertHintWasFree(router);
            EvidenceFrame.Capture("tutorial-hint-delivered", () =>
            {
                var board = gameplay.transform.Find("BoardArea").GetComponent<BoardView>();
                AssertBoardFits(board);
                AssertHintTargets(router, board, cue);
            });
            yield return EvidenceFrame.Record("06-hint-delivered", 1.0f);

            router.ShowGameplay(3);
            AssertHidden(tutorial);
            Assert.That(badge.text, Is.EqualTo(router.Context.Config.HintCost.ToString()));
            hint.onClick.Invoke();
            Assert.That(gameplay.transform.Find("CoinShortage").gameObject.activeSelf, Is.True);
            AssertSteps(router, 5);
            AssertHintWasFree(router);
        }

        [UnityTest]
        public IEnumerator HintGuide_WithExistingFreeAllowance_UsesOneNormalHint()
        {
            var store = StoreFor(3, 2);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = OpenLevel(store, 3);
            var gameplay = router.Gameplay;
            var hint = gameplay.transform.Find("HintButton").GetComponent<Button>();
            var board = gameplay.transform.Find("BoardArea").GetComponent<BoardView>();
            var cue = board.transform.Find("HintCue");
            var session = gameplay.Session;
            Assert.That(hint.transform.Find("Cost").GetComponent<TMP_Text>().text, Is.EqualTo(UiText.FreeHint(2)));
            hint.onClick.Invoke();
            yield return Until(() => store.Load().tutorialStep == 5);
            Assert.That(store.Load().freeHintsLeft, Is.EqualTo(1));
            Assert.That(store.Load().coins, Is.EqualTo(GameConfig.Defaults.StartingCoins));
            AssertHidden(Tutorial(gameplay));
            AssertHintWasFree(router);
            AssertSteps(router, 5);

            var move = AssertHintTargets(router, board, cue);
            session.OnCupTapped(move.From);
            session.OnCupTapped(move.To);
            Assert.That(session.Moves, Is.EqualTo(1));
            Assert.That(cue.gameObject.activeSelf, Is.False);
            yield return EvidenceFrame.Record("07-hint-followed", 0.85f);
        }

        private static Move AssertHintTargets(ScreenRouter router, BoardView board, Transform cue)
        {
            Assert.That(cue.gameObject.activeSelf, Is.True);
            Assert.That(HintProvider.TryGetHint(router.Gameplay.Session.Board, router.Context.Config.HintNodeCap,
                out var move, out _), Is.True);
            var sourceGlow = (RectTransform)cue.Find("SourceGlow");
            var source = (Vector2)cue.InverseTransformPoint(board.Cups[move.From].Root.position);
            var target = (Vector2)cue.InverseTransformPoint(board.Cups[move.To].Root.position);
            var shaft = (RectTransform)cue.Find("Shaft");
            Assert.That(Vector2.Distance(sourceGlow.anchoredPosition, source), Is.LessThan(1f));
            Assert.That(Vector2.Dot((target - source).normalized, (Vector2)(shaft.localRotation * Vector3.right)),
                Is.GreaterThan(0.99f));
            return move;
        }

        private static InMemorySaveStore StoreFor(int level, int freeHints = 3)
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            for (var i = 1; i < level; i++)
            {
                profile.RecordWin(i, 3, 3, 30);
            }

            profile.freeHintsLeft = freeHints;
            store.Save(profile);
            return store;
        }

        private static ScreenRouter OpenLevel(InMemorySaveStore store, int level, GameConfig config = null)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(config ?? GameConfig.Defaults), store));
            router.ShowGameplay(level);
            return router;
        }

        private static TutorialController Tutorial(GameplayPanel panel) =>
            panel.transform.Find("Tutorial").GetComponent<TutorialController>();

        private static void AssertGuide(TutorialController tutorial, string copy, bool withPointer = true)
        {
            var guide = tutorial.transform.Find("Guide");
            Assert.That(guide.gameObject.activeSelf, Is.True);
            Assert.That(guide.Find("Label").GetComponent<TMP_Text>().text, Is.EqualTo(copy));
            Assert.That(tutorial.transform.Find("Pointer").gameObject.activeSelf, Is.EqualTo(withPointer));
        }

        private static void AssertHidden(TutorialController tutorial)
        {
            Assert.That(tutorial.transform.Find("Guide").gameObject.activeSelf, Is.False);
            Assert.That(tutorial.transform.Find("Pointer").gameObject.activeSelf, Is.False);
        }

        private static void AssertPointerTargets(TutorialController tutorial, RectTransform target)
        {
            tutorial.LayoutPointer();
            var tip = ((RectTransform)tutorial.transform.Find("Pointer")).anchoredPosition;
            var top = tutorial.transform.InverseTransformPoint(
                target.TransformPoint(new Vector3(target.rect.center.x, target.rect.yMax, 0f)));
            Assert.That(tip.x, Is.EqualTo(top.x).Within(1f));
            Assert.That(tip.y, Is.GreaterThan(top.y));
        }

        private static void AssertSteps(ScreenRouter router, params int[] steps)
        {
            var events = router.Context.Services.AnalyticsHistory.Snapshot()
                .Where(record => record.Name == AnalyticsEvents.TutorialStep).ToArray();
            foreach (var record in events)
            {
                Assert.That(record.Parameters.Length, Is.EqualTo(1));
                Assert.That(record.Parameters[0].Name, Is.EqualTo(AnalyticsKeys.Step));
                Assert.That(record.Parameters[0].IsText, Is.False);
            }

            CollectionAssert.AreEqual(steps, events.Select(record => record.Parameters[0].Integer));
        }

        private static void AssertHintWasFree(ScreenRouter router)
        {
            var hint = router.Context.Services.AnalyticsHistory.Snapshot()
                .Single(record => record.Name == AnalyticsEvents.HintUsed);
            Assert.That(hint.Parameters.Single(parameter => parameter.Name == AnalyticsKeys.Paid).Integer, Is.Zero);
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(condition(), Is.True);
        }

        private static WaitForSecondsRealtime WaitForPanel() => new WaitForSecondsRealtime(0.24f);

        private static void Capture(TutorialController tutorial, string state)
        {
            var label = tutorial.transform.Find("Guide/Label").GetComponent<TMP_Text>();
            var board = tutorial.transform.parent.Find("BoardArea").GetComponent<BoardView>();
            EvidenceFrame.Capture(state, () =>
            {
                tutorial.LayoutPointer();
                label.ForceMeshUpdate();
                Assert.That(label.isTextOverflowing, Is.False);
                AssertBoardFits(board);
            });
        }

        private static void AssertBoardFits(BoardView board)
        {
            var area = (RectTransform)board.transform;
            foreach (var cup in board.Cups)
            {
                var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(area, cup.Root);
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(area.rect.xMin - 0.5f), cup.name);
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(area.rect.xMax + 0.5f), cup.name);
            }
        }
    }
}
