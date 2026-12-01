using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Baristack.Core.Config;

namespace Baristack.Services.RemoteConfig
{
    /// <summary>Translates between the Remote Config contract and the immutable game values.</summary>
    public static class ConfigValues
    {
        /// <summary>Returns every bundled default as an SDK-compatible value.</summary>
        public static IDictionary<string, object> Defaults(GameConfig config) => new Dictionary<string, object>
        {
            [ConfigKeys.StartingCoins] = config.StartingCoins,
            [ConfigKeys.LevelWinCoins] = config.LevelWinCoins,
            [ConfigKeys.StarBonusCoins] = config.StarBonusCoins,
            [ConfigKeys.HintCost] = config.HintCost,
            [ConfigKeys.FreeHints] = config.FreeHints,
            [ConfigKeys.RewardedCoins] = config.RewardedCoins,
            [ConfigKeys.InterstitialMinLevel] = config.InterstitialMinLevel,
            [ConfigKeys.InterstitialEveryNLevels] = config.InterstitialEveryNLevels,
            [ConfigKeys.HintNodeCap] = config.HintNodeCap,
            [ConfigKeys.ExtraCupEnabled] = config.ExtraCupEnabled,
            [ConfigKeys.Label] = config.Label,
        };

        /// <summary>Returns false when the current session's activation window expires.</summary>
        public static async Task<bool> ReadyBefore(Task<bool> fetch, TimeSpan deadline)
            => await Task.WhenAny(fetch, Task.Delay(deadline)) == fetch && await fetch;

        /// <summary>Applies recognized, valid overrides while preserving local fallback per key.</summary>
        public static GameConfig Merge(GameConfig fallback, Func<string, string> remote, out bool usedRemote)
        {
            var accepted = false;
            var config = new GameConfig(
                ReadInt(ConfigKeys.StartingCoins, fallback.StartingCoins),
                ReadInt(ConfigKeys.LevelWinCoins, fallback.LevelWinCoins),
                ReadInt(ConfigKeys.StarBonusCoins, fallback.StarBonusCoins),
                ReadInt(ConfigKeys.HintCost, fallback.HintCost),
                ReadInt(ConfigKeys.FreeHints, fallback.FreeHints),
                ReadInt(ConfigKeys.RewardedCoins, fallback.RewardedCoins),
                ReadInt(ConfigKeys.InterstitialMinLevel, fallback.InterstitialMinLevel, 4),
                ReadInt(ConfigKeys.InterstitialEveryNLevels, fallback.InterstitialEveryNLevels, 1),
                ReadInt(ConfigKeys.HintNodeCap, fallback.HintNodeCap, 1),
                ReadExtraCup(),
                ReadLabel());
            usedRemote = accepted;
            return config;

            int ReadInt(string key, int current, int minimum = 0)
            {
                if (!int.TryParse(remote(key), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ||
                    value < minimum)
                {
                    return current;
                }

                accepted = true;
                return value;
            }

            bool ReadExtraCup()
            {
                if (!bool.TryParse(remote(ConfigKeys.ExtraCupEnabled), out var extra))
                {
                    return fallback.ExtraCupEnabled;
                }

                accepted = true;
                return extra;
            }

            string ReadLabel()
            {
                var label = remote(ConfigKeys.Label);
                if (string.IsNullOrWhiteSpace(label))
                {
                    return fallback.Label;
                }

                accepted = true;
                return label;
            }
        }
    }
}
