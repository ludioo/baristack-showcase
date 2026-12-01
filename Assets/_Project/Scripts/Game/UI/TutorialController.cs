using Baristack.Core.Puzzle;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Services.Analytics;
using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Baristack.Game.UI
{
    /// <summary>Teaches tagged levels while leaving the original controls in charge of input.</summary>
    public sealed class TutorialController : MonoBehaviour
    {
        private enum Lesson
        {
            None,
            Pour,
            Undo,
            Hint,
        }

        private enum Milestone
        {
            SourceSelected = 1,
            Poured = 2,
            CupCompleted = 3,
            UndidPour = 4,
            UsedHint = 5,
        }

        [SerializeField] private RectTransform _guide;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private RectTransform _pointer;
        [SerializeField] private RectTransform _hand;

        private GameContext _context;
        private LevelSession _session;
        private BoardView _board;
        private RectTransform _undoButton;
        private RectTransform _hintButton;
        private RectTransform _target;
        private Tween _bob;
        private Lesson _lesson;
        private int _attempt;
        private bool _firstPour;

        internal bool OffersHint => _lesson == Lesson.Hint;

        internal void BeginAttempt(GameContext context, LevelSession session, BoardView board,
            RectTransform undoButton, RectTransform hintButton)
        {
            _context = context;
            _session = session;
            _board = board;
            _undoButton = undoButton;
            _hintButton = hintButton;
            StartLesson();
        }

        internal void EndAttempt()
        {
            _session = null;
            _context = null;
            _board = null;
            EndLesson();
        }

        private void StartLesson()
        {
            EndLesson();
            _attempt = _session.Attempt;
            _firstPour = false;
            var level = _session.Level;
            if (level == null || _context.Progress.BestFor(level.Index) != null)
            {
                return;
            }

            var step = _context.Progress.tutorialStep;
            _lesson = level.Tutorial switch
            {
                "tap_pour" when step < (int)Milestone.CupCompleted => Lesson.Pour,
                "undo" when step < (int)Milestone.UndidPour => Lesson.Undo,
                "hint" when step < (int)Milestone.UsedHint => Lesson.Hint,
                _ => Lesson.None,
            };

            if (_lesson == Lesson.Pour)
            {
                ShowSource();
            }
            else if (_lesson == Lesson.Hint)
            {
                Show(UiText.TutorialHint, _hintButton, 0.29f);
            }
        }

        internal void BoardChanged()
        {
            if (_session == null)
            {
                return;
            }

            if (_attempt != _session.Attempt)
            {
                StartLesson();
            }
            else if (_lesson == Lesson.Pour && !_firstPour && _session.SelectedIndex < 0)
            {
                ShowSource();
            }
        }

        internal void CupSelected(int index)
        {
            if (_lesson != Lesson.Pour || _firstPour)
            {
                return;
            }

            Record(Milestone.SourceSelected);
            Show(UiText.TutorialTapTarget, CupAt(FindTarget(index)), 0.78f);
        }

        internal void CupDeselected()
        {
            if (_lesson == Lesson.Pour && !_firstPour)
            {
                ShowSource();
            }
        }

        internal void PourApplied(Move move)
        {
            if (_lesson != Lesson.Pour)
            {
                return;
            }

            if (!_firstPour)
            {
                _firstPour = true;
                Record(Milestone.Poured);
                Show(UiText.TutorialGoal, null, 0.78f);
            }

            if (_session.Board.GetCup(move.To).IsComplete)
            {
                Record(Milestone.CupCompleted);
                EndLesson();
            }
        }

        internal void PourRejected(RejectReason reason)
        {
            if (_lesson == Lesson.Undo && reason != RejectReason.SourceEmpty && _session.CanUndo)
            {
                Show(UiText.TutorialUndo, _undoButton, 0.29f);
            }
        }

        internal void UndoApplied()
        {
            if (_lesson == Lesson.Undo && _target == _undoButton)
            {
                Record(Milestone.UndidPour);
                EndLesson();
            }
        }

        internal bool HintDelivered()
        {
            if (!OffersHint)
            {
                return false;
            }

            // The normal hint allowance was already applied to this same save when available.
            Record(Milestone.UsedHint);
            EndLesson();
            return true;
        }

        internal void LevelWon() => EndLesson();

        private void ShowSource()
        {
            var source = -1;
            for (var cup = 0; cup < _session.Board.CupCount; cup++)
            {
                if (!_session.Board.GetCup(cup).IsEmpty && FindTarget(cup) >= 0)
                {
                    source = cup;
                    break;
                }
            }

            Show(UiText.TutorialTapCup, CupAt(source), 0.78f);
        }

        private int FindTarget(int source)
        {
            var board = _session.Board;
            for (var target = 0; target < board.CupCount; target++)
            {
                if (PourRules.TryPour(board, source, target).Ok)
                {
                    return target;
                }
            }

            return -1;
        }

        private RectTransform CupAt(int index) => index >= 0 && index < _board.Cups.Length
            ? _board.Cups[index].Root
            : null;

        private void Record(Milestone milestone)
        {
            var step = (int)milestone;
            if (step <= _context.Progress.tutorialStep)
            {
                return;
            }

            _context.Progress.tutorialStep = step;
            _context.Persist();
            _context.Services.Analytics.LogEvent(AnalyticsEvents.TutorialStep,
                new AnalyticsParam(AnalyticsKeys.Step, step));
        }

        private void Show(string copy, RectTransform target, float verticalAnchor)
        {
            _label.text = copy;
            _guide.anchorMin = new Vector2(_guide.anchorMin.x, verticalAnchor);
            _guide.anchorMax = new Vector2(_guide.anchorMax.x, verticalAnchor);
            _guide.anchoredPosition = Vector2.zero;
            _guide.gameObject.SetActive(true);
            _target = target;
            _pointer.gameObject.SetActive(target != null);
            LayoutPointer();
            UpdateMotion();
        }

        private void EndLesson()
        {
            _lesson = Lesson.None;
            _target = null;
            _guide.gameObject.SetActive(false);
            _pointer.gameObject.SetActive(false);
            StopMotion();
        }

        private void LateUpdate()
        {
            if (_target == null)
            {
                return;
            }

            LayoutPointer();
            UpdateMotion();
        }

        internal void LayoutPointer()
        {
            if (_target != null)
            {
                var top = _target.TransformPoint(new Vector3(_target.rect.center.x, _target.rect.yMax, 0f));
                var local = transform.InverseTransformPoint(top);
                _pointer.anchoredPosition = new Vector2(local.x, local.y + 12f);
            }
        }

        private void UpdateMotion()
        {
            if (_target == null || _context.Progress.settings.reduceMotion)
            {
                if (_bob != null)
                {
                    StopMotion();
                }
            }
            else if (_bob == null && Application.isPlaying)
            {
                _bob = _hand.DOAnchorPosY(16f, 0.3f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine)
                    .SetUpdate(true);
            }
        }

        private void StopMotion()
        {
            _bob?.Kill();
            _bob = null;
            _hand.anchoredPosition = Vector2.zero;
        }

        private void OnDisable() => StopMotion();
    }
}
