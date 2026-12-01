using System;
using UnityEngine;

namespace Baristack.Services.Ads
{
    /// <summary>Shows an in-game reward demo and logs eligible interstitials.</summary>
    public sealed class MockAdsService : IAdsService
    {
        private Action<Action<AdResult>> _present;

        /// <summary>Called by the scene presenting the demo.</summary>
        public void BindDemo(Action<Action<AdResult>> present) => _present = present;

        /// <inheritdoc/>
        public void Initialize()
        {
        }

        /// <inheritdoc/>
        public bool IsRewardedReady => _present != null;

        /// <inheritdoc/>
        public void ShowRewarded(string placement, Action<AdResult> completed)
        {
            if (_present == null)
            {
                completed(AdResult.Unavailable);
                return;
            }

            _present(completed);
        }

        /// <inheritdoc/>
        public bool TryShowInterstitial(string placement, Action<bool> completed)
        {
            Debug.Log("[Baristack] Simulated interstitial: " + placement);
            completed(true);
            return true;
        }
    }
}
