using System;
using Baristack.Core.Config;

namespace Baristack.Core.Economy
{
    /// <summary>Computes the reward for a completed attempt.</summary>
    public static class EconomyRules
    {
        /// <summary>Returns the base reward plus the configured bonus for each earned star.</summary>
        public static int WinReward(int stars, GameConfig config)
        {
            if (stars < 1 || stars > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(stars));
            }

            return (int)Math.Min(int.MaxValue, config.LevelWinCoins + (long)config.StarBonusCoins * stars);
        }
    }
}
