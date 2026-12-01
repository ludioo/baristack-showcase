namespace Baristack.Game.UI
{
    public static class UiText
    {
        public const string Title = "Baristack";
        public const string Pause = "Pause";
        public const string Resume = "Resume";
        public const string Restart = "Restart";
        public const string Undo = "Undo";
        public const string Menu = "Menu";
        public const string Settings = "Settings";
        public const string SoundEffects = "Sound effects";
        public const string Music = "Music";
        public const string ComingSoon = "Coming soon";
        public const string Vibration = "Vibration";
        public const string DrinkSymbols = "Drink symbols";
        public const string ReduceMotion = "Reduce motion";
        public const string ResetProgress = "Reset progress";
        public const string ResetFirstQuestion = "Reset all levels and coins?";
        public const string ResetSecondQuestion = "Are you really sure?";
        public const string Reset = "Reset";
        public const string Credits = "Credits";
        public const string Website = "barkahmauludi.com";
        public const string CreditsWebsite = "https://barkahmauludi.com";
        public const string CreditsBody = "Made by Barkah Mauludi \u00b7 barkahmauludi.com\n"
            + "Art & sounds: Kenney (CC0) \u00b7 kenney.nl\n"
            + "Font: Fredoka (SIL OFL 1.1)\n"
            + "Tweening: DOTween by Demigiant\n"
            + "Ads & analytics: Google Mobile Ads, Firebase (test configuration)";
        public const string RestartQuestion = "Start this order again?";
        public const string Stuck = "No moves \u2014 Undo or Restart";
        public const string Yes = "Yes";
        public const string No = "No";
        public const string WatchDemo = "Watch demo";
        public const string Play = "Play";
        public const string PlayAgain = "Play again";
        public const string MissingLevel = "This level is unavailable.";
        public const string RecoveredSave = "Fresh start! Your progress file was reset.";
        public const string AllOrdersServed = "All 30 orders served! New levels coming soon.";
        public const string OrderServed = "Order served!";
        public const string AllDone = "All done!";
        public const string Next = "Next";
        public const string Replay = "Replay";
        public const string Levels = "Levels";
        public const string Back = "Back";
        public const string Locked = "Locked";
        public const string Hint = "Hint";
        public const string TutorialTapCup = "Tap a cup";
        public const string TutorialTapTarget = "Now tap where to pour";
        public const string TutorialGoal = "Fill each cup with one drink!";
        public const string TutorialUndo = "Oops? Tap Undo.";
        public const string TutorialHint = "Stuck? A hint shows the next move.";
        public const string FindingHint = "Finding…";
        public const string HintUnavailable = "Stuck? Try Undo or Restart.";
        public const string InvalidPour = "Can't pour there.";
        public const string EmptyPourSource = "Pick a cup with a drink.";
        public const string NeedCoins = "Need more coins for a hint.";
        public const string Close = "Close";
        public const string Shop = "Shop";
        public const string ExtraCup = "+Cup";
        public const string Used = "Used";
        public const string Ad = "Ad";
        public const string RemoveAds = "Remove Ads (Demo)";
        public const string GetDemo = "Get (demo)";
        public const string Owned = "Owned";
        public const string Confirm = "Confirm";
        public const string Cancel = "Cancel";
        public const string RemoveAdsConfirm = "This demo turns off ads between levels. No payment is made.";
        public const string ShopFooter = "Portfolio demo. Android ads are Google test ads.";
        public const string DemoAd = "Demo ad";
        public const string DemoAdBody = "This is a demo ad (portfolio build).";
        public const string AdUnavailable = "No ad right now, try again soon.";
        public const string AdClosedEarly = "Watch the full ad to get your reward.";
        public const string RewardGranted = "Reward granted!";

        public static string Version(string current) => $"v{current}";

        public static string Level(int index) => $"Level {index}";

        public static string FreeHint(int count) => $"Free {count}";

        public static string CoinReward(int count) => $"+{count} coins";

        public static string FreeCoins(int coins) => $"Free coins (+{coins})";

        public static string WatchAd(int coins) => $"Watch ad (+{coins})";

        public static string Continue(int index) => $"Continue · Level {index}";

        public static string FinishFirst(int index) => $"Finish level {index} first";

        public static string MovesAndPar(int moves, int par) => $"Moves {moves} · Par {par}";

        public static string Rating(int stars) => $"{stars} / 3 stars";
    }
}
