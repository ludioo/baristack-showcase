#if UNITY_ANDROID && !UNITY_EDITOR && BARISTACK_GMA
using System;
using System.Threading;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;

namespace Baristack.Services.Ads
{
    /// <summary>AdMob transport for the Android player using Google test units.</summary>
    public sealed class AdMobAdsService : IAdsService
    {
        private readonly AdsConfig _config;
        private RewardedAd _rewarded;
        private InterstitialAd _interstitial;
        private bool _started;
        private bool _initialized;
        private bool _loadingReward;
        private bool _loadingInterstitial;
        private bool _showing;
        private DateTime _retryReward;
        private DateTime _retryInterstitial;

        /// <summary>Uses the project’s Google demo ad units.</summary>
        public AdMobAdsService(AdsConfig config) => _config = config;

        /// <inheritdoc/>
        public bool IsRewardedReady
        {
            get
            {
                if (_showing)
                {
                    return false;
                }

                if (_rewarded?.CanShowAd() == true)
                {
                    return true;
                }

                LoadRewarded();
                return false;
            }
        }

        /// <inheritdoc/>
        public void Initialize()
        {
            if (_started)
            {
                return;
            }

            _started = true;
            MobileAds.Initialize(status => OnMainThread(() =>
            {
                _initialized = status != null;
                LoadRewarded();
                LoadInterstitial();
            }));
        }

        /// <inheritdoc/>
        public void ShowRewarded(string placement, Action<AdResult> completed)
        {
            if (!IsRewardedReady)
            {
                completed(AdResult.Unavailable);
                return;
            }

            var ad = _rewarded;
            _rewarded = null;
            _showing = true;
            var earned = 0;
            var finished = false;
            ad.OnAdFullScreenContentClosed += () => OnMainThread(() => Finish(
                Volatile.Read(ref earned) == 1 ? AdResult.Rewarded : AdResult.ClosedEarly));
            ad.OnAdFullScreenContentFailed += _ => OnMainThread(() => Finish(AdResult.Unavailable));
            ad.Show(_ => Interlocked.Exchange(ref earned, 1));

            void Finish(AdResult result)
            {
                if (finished)
                {
                    return;
                }

                finished = true;
                _showing = false;
                ad.Destroy();
                LoadRewarded();
                completed(result);
            }
        }

        /// <inheritdoc/>
        public bool TryShowInterstitial(string placement, Action<bool> completed)
        {
            if (_showing || _interstitial?.CanShowAd() != true)
            {
                LoadInterstitial();
                return false;
            }

            var ad = _interstitial;
            _interstitial = null;
            _showing = true;
            var opened = 0;
            var finished = false;
            ad.OnAdFullScreenContentOpened += () => Interlocked.Exchange(ref opened, 1);
            ad.OnAdFullScreenContentClosed += () => OnMainThread(() => Finish(Volatile.Read(ref opened) == 1));
            ad.OnAdFullScreenContentFailed += _ => OnMainThread(() => Finish(false));
            ad.Show();
            return true;

            void Finish(bool shown)
            {
                if (finished)
                {
                    return;
                }

                finished = true;
                _showing = false;
                ad.Destroy();
                LoadInterstitial();
                completed(shown);
            }
        }

        private void LoadRewarded()
        {
            if (!_initialized || _loadingReward || DateTime.UtcNow < _retryReward)
            {
                return;
            }

            _rewarded?.Destroy();
            _rewarded = null;
            _loadingReward = true;
            RewardedAd.Load(_config.Rewarded, new AdRequest(), (ad, error) => OnMainThread(() =>
            {
                _loadingReward = false;
                if (error != null || ad == null)
                {
                    ad?.Destroy();
                    _retryReward = DateTime.UtcNow.AddSeconds(5);
                    return;
                }

                _rewarded = ad;
            }));
        }

        private void LoadInterstitial()
        {
            if (!_initialized || _loadingInterstitial || DateTime.UtcNow < _retryInterstitial ||
                _interstitial?.CanShowAd() == true)
            {
                return;
            }

            _interstitial?.Destroy();
            _interstitial = null;
            _loadingInterstitial = true;
            InterstitialAd.Load(_config.Interstitial, new AdRequest(), (ad, error) => OnMainThread(() =>
            {
                _loadingInterstitial = false;
                if (error != null || ad == null)
                {
                    ad?.Destroy();
                    _retryInterstitial = DateTime.UtcNow.AddSeconds(5);
                    return;
                }

                _interstitial = ad;
            }));
        }

        private static void OnMainThread(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);
    }
}
#endif
