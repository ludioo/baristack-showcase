using Baristack.Core.Config;

namespace Baristack.Core.Economy
{
    /// <summary>Determines whether a completed level is eligible for an interstitial.</summary>
    public static class AdPacing
    {
        /// <summary>Combines eligibility, the completion interval and the stored demo preference.</summary>
        public static bool ShouldShowInterstitial(int levelIndex, int completedSinceLast, GameConfig config, bool removeAdsDemo)
        {
            return !removeAdsDemo && levelIndex >= config.InterstitialMinLevel &&
                completedSinceLast >= config.InterstitialEveryNLevels;
        }
    }
}
