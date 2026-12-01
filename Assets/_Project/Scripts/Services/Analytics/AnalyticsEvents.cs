namespace Baristack.Services.Analytics
{
    /// <summary>Firebase event names defined by docs/data-model.md.</summary>
    public static class AnalyticsEvents
    {
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string LevelRestart = "level_restart";
        public const string HintUsed = "hint_used";
        public const string HintUnavailable = "hint_unavailable";
        public const string UndoUsed = "undo_used";
        public const string AdRewardedRequest = "ad_rewarded_request";
        public const string AdRewardedComplete = "ad_rewarded_complete";
        public const string AdRewardedFailed = "ad_rewarded_failed";
        public const string AdInterstitialShown = "ad_interstitial_shown";
        public const string RemoveAdsDemo = "remove_ads_demo";
        public const string SettingsChanged = "settings_changed";
        public const string TutorialStep = "tutorial_step";
    }
}
