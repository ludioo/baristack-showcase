using System;

namespace Baristack.Services.Ads
{
    /// <summary>Requests optional rewards and interstitials without exposing the platform SDK.</summary>
    public interface IAdsService
    {
        /// <summary>Starts the provider and preloads when supported.</summary>
        void Initialize();

        /// <summary>Whether rewarded content can be requested immediately.</summary>
        bool IsRewardedReady { get; }

        /// <summary>Reports the reward outcome once the player can return to the game.</summary>
        void ShowRewarded(string placement, Action<AdResult> completed);

        /// <summary>Returns false if no interstitial can show. Accepted requests report whether it opened.</summary>
        bool TryShowInterstitial(string placement, Action<bool> completed);
    }
}
