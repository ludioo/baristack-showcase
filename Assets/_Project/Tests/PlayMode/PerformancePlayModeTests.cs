using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Baristack.Core.Puzzle;
using Baristack.Core.Solver;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Baristack.Tests.PlayMode
{
    public sealed class PerformancePlayModeTests
    {
        [UnityTest]
        public IEnumerator L030HintLeadsToAPourInBothPortraitViewports()
        {
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.highestUnlockedLevel = 30;
            profile.coins = 999;
            profile.settings.drinkSymbols = true;
            store.Save(profile);

            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;

            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(), store));
            var gameplay = router.Gameplay;
            var board = gameplay.GetComponentInChildren<BoardView>(true);
            var hint = gameplay.transform.Find("HintButton").GetComponent<Button>();
            var undo = gameplay.transform.Find("UndoButton").GetComponent<Button>();
            var pause = gameplay.transform.Find("PauseButton").GetComponent<Button>();
            var badge = hint.transform.Find("Cost").GetComponent<TMP_Text>();
            var cue = gameplay.transform.Find("BoardArea/HintCue");
            var staticBackground = gameplay.transform.Find("Background");
            Assert.That(staticBackground.GetComponent<Canvas>().overrideSorting, Is.False);
            Assert.That(staticBackground.GetComponent<GraphicRaycaster>(), Is.Null);
            Assert.That(staticBackground.GetComponent<Image>().raycastTarget, Is.False);

            var hasGraphics = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
            var viewports = hasGraphics ? new[] { (1080, 1920), (720, 1600) } : new[] { (0, 0) };
            foreach (var (width, height) in viewports)
            {
                using var viewport = hasGraphics ? new PortraitViewport(width, height) : null;
                router.ShowGameplay(30);
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.That(gameplay.Session.Level.Index, Is.EqualTo(30));
                var result = BfsSolver.Solve(gameplay.Session.Board, router.Context.Config.HintNodeCap);
                Assert.That(result.Solvable, Is.True);
                Assert.That(result.HitCap, Is.False);
                var move = result.Moves[0];
                var source = board.Cups[move.From];
                var target = board.Cups[move.To];

                if (hasGraphics)
                {
                    Assert.That(EventSystem.current, Is.Not.Null);
                    Assert.That(FirstHit((RectTransform)pause.transform), Is.EqualTo(pause.gameObject));
                    if (width == 1080)
                    {
                        AssertHitSize(hint);
                        AssertHitSize(undo);
                        AssertHitSize(pause);
                    }
                }

                var clock = Stopwatch.StartNew();
                Click(hint.gameObject, hasGraphics);
                var findingMs = clock.Elapsed.TotalMilliseconds;
                Assert.That(badge.text, Is.EqualTo(UiText.FindingHint));
                yield return Until(() => cue.gameObject.activeSelf);
                var hintMs = clock.Elapsed.TotalMilliseconds;
                if (width == 1080)
                {
                    EvidenceFrame.Capture("l030-hint");
                }

                clock.Restart();
                Click(source.gameObject, hasGraphics);
                Assert.That(gameplay.Session.SelectedIndex, Is.EqualTo(move.From));
                Assert.That(source.Root.Find("SelectionGlow").GetComponent<Image>().enabled, Is.True);
                var selectMs = clock.Elapsed.TotalMilliseconds;
                var startPose = source.Root.anchoredPosition;
                clock.Restart();
                Click(target.gameObject, hasGraphics);
                Assert.That(gameplay.Session.Moves, Is.EqualTo(1));
                yield return Until(() => source.Root.anchoredPosition != startPose);
                var pourMs = clock.Elapsed.TotalMilliseconds;
                yield return Until(() => !gameplay.Session.InputLocked);

                Click(undo.gameObject, hasGraphics);
                Assert.That(gameplay.Session.Moves, Is.Zero);
                var invalid = Array.Find(board.Cups, cup => cup.Index != move.From &&
                    !PourRules.TryPour(gameplay.Session.Board, move.From, cup.Index).Ok);
                Assert.That(invalid, Is.Not.Null);
                Click(source.gameObject, hasGraphics);
                clock.Restart();
                Click(invalid.gameObject, hasGraphics);
                var invalidToast = router.transform.parent.Find("Toast/Bubble/Label").GetComponent<TMP_Text>();
                Assert.That(invalidToast.text, Is.EqualTo(UiText.InvalidPour));
                Assert.That(invalidToast.gameObject.activeInHierarchy, Is.True);
                Assert.That(gameplay.Session.Moves, Is.Zero);
                var invalidMs = clock.Elapsed.TotalMilliseconds;
                Click(pause.gameObject, hasGraphics);
                var modal = router.transform.parent.Find("PausePanel");
                Assert.That(modal.GetComponent<UIPanel>().IsShown, Is.True);
                if (hasGraphics)
                {
                    Canvas.ForceUpdateCanvases();
                    Camera.main.Render();
                    var hit = FirstHit(source.Root);
                    Assert.That(hit != null && (hit.transform == modal || hit.transform.IsChildOf(modal)), Is.True);
                }

                TestContext.Out.WriteLine(FormattableString.Invariant(
                    $"L030 {width}x{height} | cap {router.Context.Config.HintNodeCap} | {result.NodesExpanded} nodes | 3 taps | finding {findingMs:F2} ms | arrow {hintMs:F2} ms | selected {selectMs:F2} ms | pour pose {pourMs:F2} ms | invalid toast {invalidMs:F2} ms"));
                router.ShowMainMenu();
                yield return null;
            }

#if UNITY_EDITOR
            yield return IdleProfilerEvidence.CaptureL001AndHints(router);
#endif
        }

        private static IEnumerator Until(Func<bool> predicate)
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(predicate(), Is.True);
        }

        private static void AssertHitSize(Button button)
        {
            var rect = (RectTransform)button.targetGraphic.transform;
            Assert.That(rect.rect.width, Is.GreaterThanOrEqualTo(120), button.name);
            Assert.That(rect.rect.height, Is.GreaterThanOrEqualTo(120), button.name);
        }

        private static void Click(GameObject expected, bool raycast)
        {
            var rect = (RectTransform)expected.transform;
            var data = new PointerEventData(EventSystem.current)
            {
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(Camera.main, rect.TransformPoint(rect.rect.center))
            };
            var hit = raycast ? FirstHit(data) : expected;
            Assert.That(hit, Is.Not.Null, expected.name);
            Assert.That(ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit), Is.EqualTo(expected));
            Assert.That(ExecuteEvents.Execute(expected, data, ExecuteEvents.pointerClickHandler), Is.True);
        }

        private static GameObject FirstHit(RectTransform rect)
        {
            var point = RectTransformUtility.WorldToScreenPoint(Camera.main, rect.TransformPoint(rect.rect.center));
            return FirstHit(new PointerEventData(EventSystem.current) { position = point });
        }

        private static GameObject FirstHit(PointerEventData data)
        {
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            return hits.Count == 0 ? null : hits[0].gameObject;
        }

        private sealed class PortraitViewport : IDisposable
        {
            private readonly Camera _camera = Camera.main;
            private readonly Canvas _canvas = Object.FindFirstObjectByType<Canvas>().rootCanvas;
            private readonly float _previousScale;
            private readonly RenderTexture _previousTarget;
            private readonly RenderTexture _target;

            internal PortraitViewport(int width, int height)
            {
                _previousTarget = _camera.targetTexture;
                _previousScale = _canvas.scaleFactor;
                _target = RenderTexture.GetTemporary(width, height, 24);
                _camera.targetTexture = _target;
                _canvas.scaleFactor = Mathf.Sqrt(width / 1080f * height / 1920f);
                Canvas.ForceUpdateCanvases();
            }

            public void Dispose()
            {
                _camera.targetTexture = _previousTarget;
                _canvas.scaleFactor = _previousScale;
                RenderTexture.ReleaseTemporary(_target);
                Canvas.ForceUpdateCanvases();
            }
        }
    }
}
