using System;
using System.Collections;
using System.Collections.Generic;
using Baristack.Core.Config;
using Baristack.Core.Puzzle;
using Baristack.Core.Solver;
using Baristack.Game.Content;
using Baristack.Game.Gameplay;
using Baristack.Services.Analytics;
using Baristack.Services.Audio;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Runs the puzzle board, gameplay HUD, and restart flow.</summary>
    public sealed class GameplayPanel : UIPanel
    {
        private static readonly ProfilerMarker HintMarker = new ProfilerMarker("Baristack.Hint");
        private static readonly ProfilerMarker LevelLoadMarker = new ProfilerMarker("Baristack.LevelLoad");

        [SerializeField] private LevelCatalog _levelCatalog;
        [SerializeField] private DrinkCatalog _drinkCatalog;
        [SerializeField] private BoardView _boardView;
        [SerializeField] private PourAnimator _pourAnimator;
        [SerializeField] private TMP_Text _levelLabel;
        [SerializeField] private TMP_Text _movesLabel;
        [SerializeField] private Button _undoButton;
        [SerializeField] private Button _restartButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _pauseButton;
        [SerializeField] private GameObject _stuckBanner;
        [SerializeField] private GameObject _restartDialog;
        [SerializeField] private Button _restartConfirm;
        [SerializeField] private Button _restartCancel;
        [SerializeField] private CoinCounter _coins;
        [SerializeField] private Button _hintButton;
        [SerializeField] private TMP_Text _hintBadge;
        [SerializeField] private Image _hintCoin;
        [SerializeField] private HintCue _hintCue;
        [SerializeField] private TutorialController _tutorial;
        [SerializeField] private GameObject _shortage;
        [SerializeField] private Button _shortageClose;
        [SerializeField] private Button _shortageWatch;
        [SerializeField] private TMP_Text _shortageWatchLabel;
        [SerializeField] private Button _extraCup;
        [SerializeField] private TMP_Text _extraCupBadge;
        [SerializeField] private Image _extraCupAdIcon;
        [SerializeField] private Sprite _liquidBottom;
        [SerializeField] private Sprite _liquidMid;

        private readonly LevelSession _session = new LevelSession();
        private ScreenRouter _router;
        private Action _finishPour;
        private bool _pourAnimating;
        private int _shownLevel = -1;
        private int _shownMoves = -1;
        private int _shownPar = -1;
        private int _shownRewardedCoins = -1;
        private int _hintOfferValue = -1;
        private bool _hintOfferUsesCoins;
        private string _hintOffer;
        private bool _reduceMotion;
        private int _pourTarget = -1;
        private Coroutine _hint;
        private int _lastReward;
        private int _hintsUsed;
        private int _undos;
        private float _startedAt;
        private readonly Dictionary<int, int> _attempts = new Dictionary<int, int>();

        public LevelSession Session => _session;
        public LevelCatalog Catalog => _levelCatalog;

        public void BindRouter(ScreenRouter router)
        {
            _router = router;
        }

        internal void ApplyPresentationPreferences(bool drinkSymbols, bool reduceMotion)
        {
            var justReduced = reduceMotion && !_reduceMotion;
            _reduceMotion = reduceMotion;
            _boardView.SetSymbolsVisible(drinkSymbols);
            _boardView.SetReduceMotion(reduceMotion, _session.SelectedIndex);
            _hintCue.SetReduceMotion(reduceMotion);
            if (justReduced)
            {
                _pourAnimator?.FinishActive();
                _boardView.FinishWin();
                _boardView.ClearJuice();
            }
        }

        internal void ClearTransientEffects() => _boardView.ClearJuice();

        public override void Hide()
        {
            _boardView.ClearJuice();
            base.Hide();
        }

        private void Awake()
        {
            _finishPour = OnPourFinished;
            _hintButton.onClick.AddListener(RequestHint);
            _pauseButton.onClick.AddListener(() => _router.ShowPause());
            _shortageClose.onClick.AddListener(() => _shortage.SetActive(false));
            _shortageWatch.onClick.AddListener(() => _router.RequestCoins(true));
            _extraCup.onClick.AddListener(() => _router.RequestExtraCup());
            if (_undoButton != null)
            {
                _undoButton.onClick.AddListener(OnUndo);
            }

            if (_restartButton != null)
            {
                _restartButton.onClick.AddListener(ShowRestartConfirmation);
            }

            if (_restartConfirm != null)
            {
                _restartConfirm.onClick.AddListener(OnRestartConfirmed);
            }

            if (_restartCancel != null)
            {
                _restartCancel.onClick.AddListener(() => SetRestartDialog(false));
            }

            if (_menuButton != null)
            {
                _menuButton.onClick.AddListener(GoMenu);
            }
        }

        private void OnEnable()
        {
            _session.CupSelected += OnCupSelected;
            _session.CupDeselected += OnCupDeselected;
            _session.PourApplied += OnPourApplied;
            _session.PourRejected += OnPourRejected;
            _session.LevelWon += OnLevelWon;
            _session.BoardReset += OnBoardReset;
            _session.MovesChanged += OnMovesChanged;
            _session.StuckChanged += RefreshStuck;
            _boardView.LayoutChanged += _hintCue.RefreshLayout;
        }

        private void OnDisable()
        {
            _session.CupSelected -= OnCupSelected;
            _session.CupDeselected -= OnCupDeselected;
            _session.PourApplied -= OnPourApplied;
            _session.PourRejected -= OnPourRejected;
            _session.LevelWon -= OnLevelWon;
            _session.BoardReset -= OnBoardReset;
            _session.MovesChanged -= OnMovesChanged;
            _boardView.LayoutChanged -= _hintCue.RefreshLayout;
            ClearHint();
            _session.StuckChanged -= RefreshStuck;
            _tutorial?.EndAttempt();
            CancelPour();
        }

        public bool TryStartLevel(int oneBasedIndex)
        {
            using var sample = LevelLoadMarker.Auto();
            if (_levelCatalog == null || _drinkCatalog == null || !_levelCatalog.TryLoad(oneBasedIndex, out var level))
            {
                return false;
            }

            CancelPour();
            _boardView.ClearJuice();
            _tutorial?.EndAttempt();
            ClearHint();
            _shortage.SetActive(false);
            _lastReward = 0;
            _boardView.Configure(_session, _drinkCatalog, _liquidBottom, _liquidMid,
                _router.Context.Progress.settings.drinkSymbols);
            _session.Load(level);
            RecordStart();
            if (!isActiveAndEnabled)
            {
                _boardView.Rebuild();
            }
            SetRestartDialog(false);

            _tutorial?.BeginAttempt(_router.Context, _session, _boardView,
                (RectTransform)_undoButton.transform, (RectTransform)_hintButton.transform);
            RefreshHud();
            RefreshStuck();
            Show();
            return true;
        }

        private void OnCupSelected(int index)
        {
            PlayFeedback(SfxId.Tap);
            if (_boardView != null)
            {
                _boardView.SetSelected(index);
            }

            _tutorial?.CupSelected(index);
        }

        private void OnCupDeselected()
        {
            if (_boardView != null)
            {
                _boardView.ClearSelection();
            }

            _tutorial?.CupDeselected();
        }

        private void OnPourApplied(Move move)
        {
            _router?.ClearInvalidPourToast();
            _tutorial?.PourApplied(move);
            _pourAnimating = true;
            _pourTarget = move.To;
            PlayFeedback(SfxId.Pour);
            PulseIfEnabled();
            _hintButton.interactable = false;
            _extraCup.interactable = false;
            if (_pourAnimator != null)
            {
                _pourAnimator.Play(move, _reduceMotion, _finishPour);
            }
            else
            {
                OnPourFinished();
            }
        }

        private void OnPourFinished()
        {
            _pourAnimating = false;
            _session.SetInputLocked(false);
            if (_boardView != null)
            {
                _boardView.RefreshAll();
            }

            var target = _pourTarget;
            _pourTarget = -1;
            if (target >= 0 && _session.Board.GetCup(target).IsComplete)
            {
                PlayFeedback(SfxId.CupComplete);
                PulseIfEnabled();
                if (!_reduceMotion && CanReceiveInput)
                {
                    _boardView.PlayCupCompletion(target);
                }
            }

            if (_session.IsWon)
            {
                ShowWin(celebrateOnBoard: true);
            }
            else
            {
                RefreshStuck();
            }

            RefreshHud();
        }

        private void OnPourRejected(int index, RejectReason reason)
        {
            _tutorial?.PourRejected(reason);
            PlayFeedback(SfxId.Invalid);
            _router?.ShowToast(reason == RejectReason.SourceEmpty ? UiText.EmptyPourSource : UiText.InvalidPour);
            if (!_reduceMotion && _pourAnimator != null)
            {
                _pourAnimator.Shake(index);
            }
        }

        private void PulseIfEnabled()
        {
            var context = _router?.Context;
            if (context != null && context.Progress.settings.haptics)
            {
                context.Services.Haptics.Pulse();
            }
        }

        private void CancelPour()
        {
            _pourAnimator?.KillActive();
            _pourAnimating = false;
            _pourTarget = -1;
            _session.SetInputLocked(false);
        }

        private void OnLevelWon()
        {
            _tutorial?.LevelWon();
            _lastReward = _router != null
                ? _router.RecordWin(_session, (int)(Time.realtimeSinceStartup - _startedAt), _hintsUsed, _undos)
                : 0;
            RefreshHud();
            if (!_pourAnimating)
            {
                ShowWin();
            }
        }

        private void OnBoardReset()
        {
            CancelPour();
            _boardView.ClearJuice();
            ClearHint();
            if (_boardView != null)
            {
                if (_boardView.Cups == null || _boardView.Cups.Length != _session.Board.CupCount)
                {
                    _boardView.Rebuild();
                }
                else
                {
                    _boardView.RefreshAll();
                }
            }

            _tutorial?.BoardChanged();
            SetRestartDialog(false);
            RefreshHud();
        }

        private void OnMovesChanged()
        {
            ClearHint();
            RefreshHud();
        }

        internal void RefreshHud()
        {
            var level = _session.Level;
            if (_levelLabel != null && level != null && _shownLevel != level.Index)
            {
                _shownLevel = level.Index;
                _levelLabel.text = UiText.Level(_shownLevel);
            }

            if (_movesLabel != null && level != null && (_shownMoves != _session.Moves || _shownPar != level.Par))
            {
                _shownMoves = _session.Moves;
                _shownPar = level.Par;
                _movesLabel.text = UiText.MovesAndPar(_shownMoves, _shownPar);
            }

            if (_undoButton != null)
            {
                _undoButton.interactable = _session.CanUndo;
            }

            if (_router?.Context == null)
            {
                return;
            }

            var context = _router.Context;
            _extraCup.gameObject.SetActive(context.Config.ExtraCupEnabled);
            _extraCup.interactable = _session.CanUseExtraCup && !_pourAnimating;
            _extraCupAdIcon.enabled = !_session.UsedExtraCup;
            _extraCupBadge.rectTransform.anchorMin = new Vector2(_extraCupAdIcon.enabled ? 0.39f : 0.06f, 0.09f);
            _extraCupBadge.text = _session.UsedExtraCup ? UiText.Used : UiText.Ad;
            if (_shownRewardedCoins != context.Config.RewardedCoins)
            {
                _shownRewardedCoins = context.Config.RewardedCoins;
                _shortageWatchLabel.text = UiText.WatchAd(_shownRewardedCoins);
            }
            _coins.Show(context.Wallet.Coins);
            _hintButton.interactable = _hint == null && !_pourAnimating && !_session.IsWon && !_session.InputLocked;
            if (_hint == null || _hintCue.gameObject.activeSelf)
            {
                var freeHints = context.Wallet.FreeHints;
                if (freeHints == 0 && _tutorial?.OffersHint == true)
                {
                    freeHints = 1;
                }

                _hintCoin.enabled = freeHints == 0;
                _hintBadge.rectTransform.anchorMin = new Vector2(_hintCoin.enabled ? 0.38f : 0.06f, 0.09f);
                var value = _hintCoin.enabled ? context.Config.HintCost : freeHints;
                if (_hintOfferValue != value || _hintOfferUsesCoins != _hintCoin.enabled)
                {
                    _hintOfferValue = value;
                    _hintOfferUsesCoins = _hintCoin.enabled;
                    _hintOffer = _hintOfferUsesCoins ? value.ToString() : UiText.FreeHint(value);
                }

                _hintBadge.text = _hintOffer;
            }
        }

        internal bool GrantExtraCup(int attempt)
        {
            if (!isActiveAndEnabled || _session.Attempt != attempt || !_session.TryAddExtraCup())
            {
                return false;
            }

            _boardView.SlideInExtraCup(_router.Context.Progress.settings.reduceMotion);
            return true;
        }

        internal void PresentCoinReward()
        {
            _shortage.SetActive(false);
            RefreshHud();
        }

        private void RequestHint()
        {
            if (_hint != null || !_hintButton.interactable || _session.Board == null ||
                _session.IsWon || _session.InputLocked || _pourAnimating || _shortage.activeSelf)
            {
                return;
            }

            var context = _router.Context;
            var config = context.Config;
            if (_tutorial?.OffersHint != true && !context.Wallet.CanUseHint(config.HintCost))
            {
                ShowCoinShortage();
                return;
            }

            _hintBadge.rectTransform.anchorMin = new Vector2(0.06f, 0.09f);
            _hintBadge.text = UiText.FindingHint;
            _hintCoin.enabled = false;
            _hintButton.interactable = false;
            _hint = StartCoroutine(PresentHint(config));
        }

        private IEnumerator PresentHint(GameConfig config)
        {
            yield return null;
            var context = _router.Context;
            var tutorialGrant = context.Wallet.FreeHints == 0 && _tutorial?.OffersHint == true;
            var paid = context.Wallet.FreeHints == 0 && !tutorialGrant;
            Move move;
            bool hitCap;
            bool found;
            using (HintMarker.Auto())
            {
                found = HintProvider.TryGetHint(_session.Board, config.HintNodeCap, out move, out hitCap);
            }

            if (!found)
            {
                if (hitCap)
                {
                    Debug.Log("[Baristack] Hint solver reached the node cap.");
                }

                _router.ShowToast(UiText.HintUnavailable);
                context.Services.Analytics.LogEvent(AnalyticsEvents.HintUnavailable,
                    new AnalyticsParam(AnalyticsKeys.LevelIndex, _session.Level.Index),
                    new AnalyticsParam(AnalyticsKeys.Reason, hitCap ? "node_cap" : "no_solution"));
            }
            else if (tutorialGrant || context.Wallet.TryUseHint(config.HintCost))
            {
                if (_session.ClearSelection())
                {
                    _boardView.RefreshAll();
                }

                _hintCue.Show(_boardView.Cups[move.From].Root, _boardView.Cups[move.To].Root,
                    context.Progress.settings.reduceMotion);
                if (_tutorial?.HintDelivered() != true)
                {
                    context.Persist();
                }

                _hintsUsed++;
                context.Services.Analytics.LogEvent(AnalyticsEvents.HintUsed,
                    new AnalyticsParam(AnalyticsKeys.LevelIndex, _session.Level.Index),
                    new AnalyticsParam(AnalyticsKeys.Paid, paid ? 1 : 0),
                    new AnalyticsParam(AnalyticsKeys.CoinsAfter, context.Wallet.Coins));
                RefreshHud();
                yield return new WaitForSecondsRealtime(2f);
            }
            else
            {
                ShowCoinShortage();
            }

            _hintCue.gameObject.SetActive(false);
            _hint = null;
            RefreshHud();
        }

        private void ClearHint()
        {
            if (_hint != null)
            {
                StopCoroutine(_hint);
                _hint = null;
            }

            _hintCue.gameObject.SetActive(false);
        }

        private void RefreshStuck()
        {
            if (_stuckBanner != null)
            {
                _stuckBanner.SetActive(_session.IsStuck && !_session.IsWon);
            }
        }

        private void ShowWin(bool celebrateOnBoard = false)
        {
            if (_stuckBanner != null)
            {
                _stuckBanner.SetActive(false);
            }

            if (celebrateOnBoard && !_reduceMotion && CanReceiveInput)
            {
                _boardView.PlayWin(PresentWin);
            }
            else
            {
                PresentWin();
            }
        }

        private void PresentWin() => _router?.ShowCompletion(_session, _lastReward);

        private void OnUndo()
        {
            var before = _session.Moves;
            _session.Undo();
            if (_session.Moves < before)
            {
                _undos++;
                _tutorial?.UndoApplied();
                _router.Context.Services.Analytics.LogEvent(AnalyticsEvents.UndoUsed,
                    new AnalyticsParam(AnalyticsKeys.LevelIndex, _session.Level.Index));
            }
        }

        private void OnRestartConfirmed()
        {
            SetRestartDialog(false);
            _router.Context.Services.Analytics.LogEvent(AnalyticsEvents.LevelRestart,
                new AnalyticsParam(AnalyticsKeys.LevelIndex, _session.Level.Index),
                new AnalyticsParam(AnalyticsKeys.Moves, _session.Moves));
            _session.Restart();
            RecordStart();
        }

        internal void ClearAttemptHistory() => _attempts.Clear();

        private void RecordStart()
        {
            _startedAt = Time.realtimeSinceStartup;
            _hintsUsed = 0;
            _undos = 0;
            var level = _session.Level;
            _attempts.TryGetValue(level.Index, out var starts);
            _attempts[level.Index] = starts + 1;
            _router.Context.Services.Analytics.LogEvent(AnalyticsEvents.LevelStart,
                new AnalyticsParam(AnalyticsKeys.LevelIndex, level.Index),
                new AnalyticsParam(AnalyticsKeys.LevelId, level.Id),
                new AnalyticsParam(AnalyticsKeys.Attempt, starts + 1));
        }

        internal bool TryDismissDialog()
        {
            if (_restartDialog.activeSelf)
            {
                SetRestartDialog(false);
                return true;
            }

            if (!_shortage.activeSelf)
            {
                return false;
            }

            _shortage.SetActive(false);
            return true;
        }

        internal void ShowRestartConfirmation()
        {
            if (!_session.IsWon)
            {
                SetRestartDialog(true);
            }
        }

        private void SetRestartDialog(bool visible)
        {
            if (_restartDialog != null && _restartDialog.activeSelf != visible)
            {
                _restartDialog.SetActive(visible);
                if (visible)
                {
                    PlayFeedback(SfxId.PanelOpen);
                }
            }
        }

        private void ShowCoinShortage()
        {
            if (!_shortage.activeSelf)
            {
                _shortage.SetActive(true);
                PlayFeedback(SfxId.PanelOpen);
            }
        }

        private void GoMenu()
        {
            CancelPour();
            Hide();
            if (_router != null)
            {
                _router.ShowMainMenu();
            }
        }
    }
}
