using System;

namespace Baristack.Core.Config
{
    /// <summary>Immutable, typed values used by one game configuration.</summary>
    public sealed class GameConfig
    {
        /// <summary>Maximum search nodes used by the local Hint fallback.</summary>
        public const int DefaultHintNodeCap = 10_000;

        /// <summary>Fallback used before optional remote values are available.</summary>
        public static GameConfig Defaults { get; } = new GameConfig();

        public int StartingCoins { get; }
        public int LevelWinCoins { get; }
        public int StarBonusCoins { get; }
        public int HintCost { get; }
        public int FreeHints { get; }
        public int RewardedCoins { get; }
        public int InterstitialMinLevel { get; }
        public int InterstitialEveryNLevels { get; }
        public int HintNodeCap { get; }
        public bool ExtraCupEnabled { get; }
        public string Label { get; }

        /// <summary>Validates local or remote input at the configuration boundary.</summary>
        public GameConfig(int startingCoins = 100, int levelWinCoins = 10, int starBonusCoins = 5,
            int hintCost = 30, int freeHints = 3, int rewardedCoins = 50, int interstitialMinLevel = 4,
            int interstitialEveryNLevels = 3, int hintNodeCap = DefaultHintNodeCap, bool extraCupEnabled = true,
            string label = "defaults")
        {
            StartingCoins = Math.Max(0, startingCoins);
            LevelWinCoins = Math.Max(0, levelWinCoins);
            StarBonusCoins = Math.Max(0, starBonusCoins);
            HintCost = Math.Max(0, hintCost);
            FreeHints = Math.Max(0, freeHints);
            RewardedCoins = Math.Max(0, rewardedCoins);
            InterstitialMinLevel = Math.Max(1, interstitialMinLevel);
            InterstitialEveryNLevels = Math.Max(1, interstitialEveryNLevels);
            HintNodeCap = Math.Max(1, hintNodeCap);
            ExtraCupEnabled = extraCupEnabled;
            Label = string.IsNullOrWhiteSpace(label) ? "defaults" : label;
        }
    }
}
