using System.Collections.Generic;
using Baristack.Core.Config;

namespace Baristack.Core.Save
{
    /// <summary>Checks the supported save version and recovers invalid player data.</summary>
    public static class SaveMigration
    {
        /// <summary>Returns a supported save or a new profile for invalid or unknown payloads.</summary>
        public static SaveData Recover(SaveData saved, out bool recovered, GameConfig config = null)
        {
            recovered = !IsValid(saved);
            return recovered ? SaveData.CreateNew(config) : saved;
        }

        private static bool IsValid(SaveData saved)
        {
            if (saved == null || saved.schemaVersion != SaveData.CurrentSchema ||
                saved.highestUnlockedLevel < 1 || saved.levels == null || saved.settings == null ||
                saved.coins < 0 || saved.freeHintsLeft < 0 || saved.levelsSinceInterstitial < 0)
            {
                return false;
            }

            var indexes = new HashSet<int>();
            foreach (var level in saved.levels)
            {
                if (level == null || level.index < 1 || level.index > saved.highestUnlockedLevel ||
                    level.bestStars < 1 || level.bestStars > 3 || level.bestMoves < 0 || !indexes.Add(level.index))
                {
                    return false;
                }
            }

            return saved.totalLevelsCompleted == saved.levels.Length;
        }
    }
}
