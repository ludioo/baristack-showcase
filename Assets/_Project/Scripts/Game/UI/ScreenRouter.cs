using System;
using Baristack.Core.Economy;
using Baristack.Core.Save;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Services;
using Baristack.Services.Ads;
using Baristack.Services.Analytics;
using Baristack.Services.Audio;
using Baristack.Services.Save;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Baristack.Game.UI
{
    /// <summary>Routes the game screens, settings and progression.</summary>
    public sealed class ScreenRouter : MonoBehaviour
    {
        [SerializeField] private MainMenuPanel _mainMenu;
        [SerializeField] private GameplayPanel _gameplay;
        [SerializeField] private LevelSelectPanel _levelSelect;
        [SerializeField] private LevelCompletePanel _levelComplete;
        [SerializeField] private ToastView _toast;
        [SerializeField] private ShopPanel _shop;
        [SerializeField] private DemoAdPanel _demoAd;
        [SerializeField] private ShellPanel _pause;
        [SerializeField] private SettingsPanel _settings;
        [SerializeField] private ShellPanel _credits;
        [SerializeField] private ResetProgressPanel _resetDialog;

        private UIPanel[] _panels;
        private UIPanel _inputPanel;
        private int _rewardRequest;
        private bool _rewardPending;
        private int _nextRequest;
        private bool _nextPending;
#if UNITY_WEBGL && !UNITY_EDITOR
        private bool _audioUnlocked;
#endif

        public UIPanel MainMenu => _mainMenu;
        public GameplayPanel Gameplay => _gameplay;
        public LevelSelectPanel LevelSelect => _levelSelect;
        public LevelCompletePanel LevelComplete => _levelComplete;
        public ShopPanel Shop => _shop;
        public DemoAdPanel DemoAd => _demoAd;
        public GameContext Context { get; private set; }

        private int LevelCount => _gameplay.Catalog != null ? _gameplay.Catalog.Count : 0;
        private int ContinueIndex => Mathf.Clamp(Context.Progress.highestUnlockedLevel, 1, LevelCount);
        private bool AllDone => LevelCount > 0 && Context.Progress.BestFor(LevelCount) != null;

        private UIPanel[] Panels => _panels ??= new UIPanel[]
        {
            _demoAd, _resetDialog, _credits, _settings, _pause, _levelComplete, _gameplay, _levelSelect, _shop, _mainMenu,
        };

        /// <summary>Overrides the profile before the first frame, such as when starting Main in QA.</summary>
        public void BindContext(GameContext context)
        {
            if (Context != null)
            {
                Context.ConfigChanged -= RefreshVisibleEconomy;
            }

            Context = context;
            Context.ConfigChanged += RefreshVisibleEconomy;
            _rewardPending = false;
            _nextPending = false;
#if UNITY_WEBGL && !UNITY_EDITOR
            _audioUnlocked = false;
#endif
            foreach (var panel in Panels)
            {
                panel.BindAudio(context.Services.Audio);
            }

            ApplyMotionPreference();
            BindAds();
        }

        private void Start()
        {
            EnsureContext();
            _mainMenu.BindRouter(this);
            _gameplay.BindRouter(this);
            _levelSelect.BindRouter(this);
            _levelComplete.BindRouter(this);
            _shop.BindRouter(this);
            ShowMainMenu();
            if (Context.RecoveredSave)
            {
                ShowToast(UiText.RecoveredSave);
            }
        }

        private void Update()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (!_audioUnlocked && (Mouse.current?.leftButton.wasPressedThisFrame == true ||
                Touchscreen.current?.primaryTouch.press.wasPressedThisFrame == true))
            {
                Context.Services.Audio.Unlock();
                _audioUnlocked = true;
            }
#endif
            // Unity routes Android Back through Escape.
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                GoBack();
            }
        }

        public void ShowMainMenu()
        {
            HideShellPanels();
            _toast.Hide();
            _shop.Hide();
            _levelSelect.Hide();
            _levelComplete.Hide();
            _gameplay.Hide();
            var text = AllDone ? UiText.PlayAgain
                : (Context.Progress.hasStartedLevel || Context.Progress.totalLevelsCompleted > 0) ? UiText.Continue(ContinueIndex) : UiText.Play;
            _mainMenu.Present(text);
            RefreshPanelInput();
        }

        public void Continue()
        {
            if (AllDone)
            {
                ShowLevels();
                ShowToast(UiText.AllOrdersServed);
                return;
            }

            ShowGameplay(ContinueIndex);
        }

        public void ShowLevels()
        {
            if (_gameplay.Catalog == null || LevelCount == 0)
            {
                ShowToast(UiText.MissingLevel);
                return;
            }

            HideShellPanels();
            _toast.Hide();
            _shop.Hide();
            _mainMenu.Hide();
            _levelComplete.Hide();
            _gameplay.Hide();
            _levelSelect.Present(_gameplay.Catalog, Context.Progress);
            RefreshPanelInput();
        }

        public void ShowGameplay(int levelOneBased)
        {
            EnsureContext();
            _gameplay.BindRouter(this);
            if (levelOneBased > Context.Progress.highestUnlockedLevel)
            {
                ShowToast(UiText.FinishFirst(Context.Progress.highestUnlockedLevel));
                return;
            }

            if (!_gameplay.TryStartLevel(levelOneBased))
            {
                ShowToast(UiText.MissingLevel);
                return;
            }

            if (!Context.Progress.hasStartedLevel)
            {
                Context.Progress.hasStartedLevel = true;
                Context.Persist();
            }

            HideShellPanels();
            _toast.Hide();
            _shop.Hide();
            _mainMenu.Hide();
            _levelSelect.Hide();
            _levelComplete.Hide();
            RefreshPanelInput();
        }

        public int RecordWin(LevelSession session, int duration, int hintsUsed, int undos)
        {
            Context.Progress.RecordWin(session.Level.Index, session.Stars, session.Moves, LevelCount);
            if (Context.Progress.levelsSinceInterstitial < int.MaxValue)
            {
                Context.Progress.levelsSinceInterstitial++;
            }

            var reward = Context.Wallet.Credit(EconomyRules.WinReward(session.Stars, Context.Config));
            Context.Persist();
            Context.Services.Analytics.LogEvent(AnalyticsEvents.LevelComplete,
                new AnalyticsParam(AnalyticsKeys.LevelIndex, session.Level.Index),
                new AnalyticsParam(AnalyticsKeys.Moves, session.Moves),
                new AnalyticsParam(AnalyticsKeys.Par, session.Level.Par),
                new AnalyticsParam(AnalyticsKeys.Stars, session.Stars),
                new AnalyticsParam(AnalyticsKeys.Duration, duration),
                new AnalyticsParam(AnalyticsKeys.HintsUsed, hintsUsed),
                new AnalyticsParam(AnalyticsKeys.Undos, undos),
                new AnalyticsParam(AnalyticsKeys.ExtraCup, session.UsedExtraCup ? 1 : 0));
            return reward;
        }

        public void ShowCompletion(LevelSession session, int reward)
        {
            if (!_gameplay.IsShown)
            {
                return;
            }

            HideShellPanels();
            _levelComplete.Present(session, session.Level.Index == LevelCount, Context.Progress.settings.reduceMotion,
                reward, Context.Wallet.Coins);
            RefreshPanelInput();
        }

        public void ShowShop()
        {
            HideShellPanels();
            _toast.Hide();
            _mainMenu.Hide();
            _gameplay.Hide();
            _levelSelect.Hide();
            _levelComplete.Hide();
            _shop.Present();
            RefreshPanelInput();
        }

        public void ShowPause()
        {
            if (_inputPanel != _gameplay || _gameplay.Session.IsWon || _rewardPending)
            {
                return;
            }

            _toast.Hide();
            _gameplay.ClearTransientEffects();
            _pause.Show();
            RefreshPanelInput();
        }

        public void Resume()
        {
            if (_inputPanel == _pause)
            {
                ClosePanel(_pause);
            }
        }

        public void RestartFromPause()
        {
            if (_inputPanel != _pause)
            {
                return;
            }

            Resume();
            _gameplay.ShowRestartConfirmation();
        }

        public void ShowSettings()
        {
            if (_inputPanel != _mainMenu && _inputPanel != _pause)
            {
                return;
            }

            _toast.Hide();
            _settings.Present(this);
            RefreshPanelInput();
        }

        public void ShowCredits()
        {
            if (_inputPanel == _settings)
            {
                _credits.Show();
                RefreshPanelInput();
            }
        }

        public void OpenCreditsWebsite()
        {
            if (_inputPanel == _credits)
            {
                Application.OpenURL(UiText.CreditsWebsite);
            }
        }

        public void ShowResetProgress()
        {
            if (_inputPanel == _settings)
            {
                _resetDialog.Present(ResetProfile, () => ClosePanel(_resetDialog));
                RefreshPanelInput();
            }
        }

        public void GoBack()
        {
            if (_inputPanel == _demoAd)
            {
                _demoAd.CloseEarly();
                return;
            }

            if (_nextPending || _rewardPending)
            {
                return;
            }

            if (_inputPanel == _resetDialog || _inputPanel == _credits || _inputPanel == _settings || _inputPanel == _pause)
            {
                ClosePanel(_inputPanel);
            }
            else if (_inputPanel == _levelComplete)
            {
                ShowLevels();
            }
            else if (_inputPanel == _gameplay)
            {
                if (!_gameplay.TryDismissDialog())
                {
                    ShowPause();
                }
            }
            else if (_inputPanel == _levelSelect || (_inputPanel == _shop && !_shop.TryDismissDialog()))
            {
                ShowMainMenu();
            }
        }

        internal void UpdateSettings(SaveSettings settings)
        {
            Context.UpdateSettings(settings);
            ApplyMotionPreference();
        }

        private void ApplyMotionPreference()
        {
            var settings = Context.Progress.settings;
            foreach (var panel in Panels)
            {
                panel.SetReduceMotion(settings.reduceMotion);
            }

            _gameplay.ApplyPresentationPreferences(settings.drinkSymbols, settings.reduceMotion);
        }

        private void RefreshPanelInput()
        {
            UIPanel firstShown = null;
            foreach (var panel in Panels)
            {
                if (firstShown == null && panel.IsShown)
                {
                    firstShown = panel;
                }

                panel.SetInputEnabled(firstShown == panel);
            }

            if (_inputPanel != firstShown)
            {
                _inputPanel = firstShown;
                EventSystem.current?.SetSelectedGameObject(null);
            }
        }

        private void ClosePanel(UIPanel panel)
        {
            panel.Hide();
            RefreshPanelInput();
        }

        private void HideShellPanels()
        {
            _resetDialog.Hide();
            _credits.Hide();
            _settings.Hide();
            _pause.Hide();
        }

        public void DisableInterstitials()
        {
            if (!Context.Progress.removeAdsDemo)
            {
                Context.Progress.removeAdsDemo = true;
                Context.Persist();
                Context.Services.Analytics.LogEvent(AnalyticsEvents.RemoveAdsDemo);
            }
        }

        public void RequestCoins(bool fromGameplay)
        {
            var owner = Context;
            var panel = fromGameplay ? (UIPanel)_gameplay : _shop;
            if (!panel.CanReceiveInput)
            {
                return;
            }

            var reward = owner.Config.RewardedCoins;
            RequestReward(fromGameplay ? AdPlacement.OutOfCoins : AdPlacement.ShopCoins, () =>
            {
                if (!panel.IsShown)
                {
                    return false;
                }

                if (owner.Wallet.Credit(reward) > 0)
                {
                    owner.Services.Audio.Play(SfxId.Coin);
                }

                owner.Persist();
                if (fromGameplay)
                {
                    _gameplay.PresentCoinReward();
                }
                else
                {
                    _shop.Refresh();
                }

                return true;
            });
        }

        public void RequestExtraCup()
        {
            var session = _gameplay.Session;
            if (!_gameplay.CanReceiveInput || !Context.Config.ExtraCupEnabled || !session.CanUseExtraCup)
            {
                return;
            }

            var attempt = session.Attempt;
            RequestReward(AdPlacement.ExtraCup, () => _gameplay.GrantExtraCup(attempt));
        }

        public void Advance(int levelIndex)
        {
            if (_nextPending || !_levelComplete.CanReceiveInput || _gameplay.Session.Level.Index != levelIndex)
            {
                return;
            }

            var progress = Context.Progress;
            if (!AdPacing.ShouldShowInterstitial(levelIndex, progress.levelsSinceInterstitial, Context.Config, progress.removeAdsDemo))
            {
                ShowGameplay(levelIndex + 1);
                return;
            }

            _nextPending = true;
            _levelComplete.SetNavigation(false);
            var request = ++_nextRequest;
            if (!Context.Services.Ads.TryShowInterstitial(AdPlacement.LevelNext, Finish))
            {
                Finish(false);
            }

            void Finish(bool shown)
            {
                if (!_nextPending || request != _nextRequest)
                {
                    return;
                }

                _nextPending = false;
                if (shown)
                {
                    progress.levelsSinceInterstitial = 0;
                    Context.Persist();
                    if (!(Context.Services.Ads is MockAdsService))
                    {
                        Context.Services.Analytics.LogEvent(AnalyticsEvents.AdInterstitialShown,
                            new AnalyticsParam(AnalyticsKeys.LevelIndex, levelIndex));
                    }
                }

                ShowGameplay(levelIndex + 1);
            }
        }

        private void RequestReward(string placement, Func<bool> grant)
        {
            if (_rewardPending)
            {
                return;
            }

            var ads = Context.Services.Ads;
            var analytics = Context.Services.Analytics;
            var analyticsPlacement = new AnalyticsParam(AnalyticsKeys.Placement, placement);
            analytics.LogEvent(AnalyticsEvents.AdRewardedRequest, analyticsPlacement);
            if (!ads.IsRewardedReady)
            {
                analytics.LogEvent(AnalyticsEvents.AdRewardedFailed, analyticsPlacement, new AnalyticsParam(AnalyticsKeys.Reason, "not_ready"));
                ShowToast(UiText.AdUnavailable);
                return;
            }

            _rewardPending = true;
            var request = ++_rewardRequest;
            ads.ShowRewarded(placement, result =>
            {
                if (!_rewardPending || request != _rewardRequest)
                {
                    return;
                }

                _rewardPending = false;
                if (result == AdResult.Rewarded)
                {
                    if (grant())
                    {
                        analytics.LogEvent(AnalyticsEvents.AdRewardedComplete, analyticsPlacement);
                        ShowToast(UiText.RewardGranted);
                    }
                }
                else
                {
                    var early = result == AdResult.ClosedEarly;
                    analytics.LogEvent(AnalyticsEvents.AdRewardedFailed, analyticsPlacement,
                        new AnalyticsParam(AnalyticsKeys.Reason, early ? "closed_early" : "unavailable"));
                    ShowToast(early ? UiText.AdClosedEarly : UiText.AdUnavailable);
                }
            });
        }

        internal void RefreshVisibleEconomy()
        {
            if (_gameplay.IsShown)
            {
                _gameplay.RefreshHud();
            }

            if (_shop.IsShown)
            {
                _shop.Refresh();
            }

            if (_mainMenu.IsShown)
            {
                _mainMenu.RefreshBalance();
            }
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        internal void ResetDevelopmentProfile() => ResetProfile();
#endif

        private void ResetProfile()
        {
            _rewardPending = false;
            _nextPending = false;
            if (_demoAd.IsShown)
            {
                _demoAd.CloseEarly();
            }

            Context.ResetProgress();
            _gameplay.ClearAttemptHistory();
            ShowMainMenu();
        }

        private void BindAds()
        {
            if (Context.Services.Ads is MockAdsService mock)
            {
                mock.BindDemo(completed =>
                {
                    _demoAd.Present(result =>
                    {
                        RefreshPanelInput();
                        completed(result);
                    });
                    RefreshPanelInput();
                });
            }

            Context.Services.Ads.Initialize();
        }

        public void ShowAllDone()
        {
            ShowMainMenu();
            ShowToast(UiText.AllOrdersServed);
        }

        public void ShowToast(string message)
        {
            var offset = _gameplay.IsShown ? 128f : _shop.IsShown ? 204f : 0f;
            _toast.Present(message, offset);
        }

        internal void ClearInvalidPourToast() => _toast.HideIf(UiText.InvalidPour, UiText.EmptyPourSource);

        private void EnsureContext()
        {
            if (Context == null)
            {
                BindContext(Bootstrap.Instance?.Context ?? new GameContext(ServiceFactory.CreateStubs(), new InMemorySaveStore()));
            }
        }

        private void OnDestroy()
        {
            if (Context != null)
            {
                Context.ConfigChanged -= RefreshVisibleEconomy;
            }
        }
    }
}
