using System;
using System.Globalization;
using Baristack.Core.Config;

namespace Baristack.Core.Save
{
    /// <summary>Versioned player progress and preferences. Field names are part of the save schema.</summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>Supported on-disk schema.</summary>
        public const int CurrentSchema = 1;

        /// <summary>Version used to validate or recover a saved payload.</summary>
        public int schemaVersion;
        /// <summary>Balance reserved for the later economy rules.</summary>
        public int coins;
        /// <summary>Remaining lifetime free hints.</summary>
        public int freeHintsLeft;
        /// <summary>Highest level that can be started from the main menu.</summary>
        public int highestUnlockedLevel;
        /// <summary>Separates the first Play label from Continue before the first win.</summary>
        public bool hasStartedLevel;
        /// <summary>Best results for levels the player has completed.</summary>
        public LevelProgress[] levels;
        /// <summary>Preferences stored alongside progression.</summary>
        public SaveSettings settings;
        /// <summary>Persisted selection for the later demo purchase.</summary>
        public bool removeAdsDemo;
        /// <summary>Ad pacing counter reserved for the live-ops phase.</summary>
        public int levelsSinceInterstitial;
        /// <summary>Last completed tutorial step.</summary>
        public int tutorialStep;
        /// <summary>Count of distinct levels completed.</summary>
        public int totalLevelsCompleted;
        /// <summary>First-open timestamp in UTC round-trip format.</summary>
        public string firstOpenUtc;

        /// <summary>Creates the first-launch state for a new profile.</summary>
        public static SaveData CreateNew(GameConfig config = null)
        {
            config ??= GameConfig.Defaults;
            return new SaveData
            {
                schemaVersion = CurrentSchema,
                coins = config.StartingCoins,
                freeHintsLeft = config.FreeHints,
                highestUnlockedLevel = 1,
                levels = Array.Empty<LevelProgress>(),
                settings = new SaveSettings { sfx = true, music = true, haptics = true, drinkSymbols = true },
                firstOpenUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            };
        }

        /// <summary>Returns the recorded best result when the player has completed the level.</summary>
        public LevelProgress BestFor(int index)
        {
            foreach (var level in levels)
            {
                if (level.index == index)
                {
                    return level;
                }
            }

            return null;
        }

        /// <summary>Records a win once per level and retains independent best result and move count.</summary>
        public void RecordWin(int index, int stars, int moves, int levelCount)
        {
            if (index < 1 || index > levelCount || index > highestUnlockedLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            if (stars < 1 || stars > 3)
            {
                throw new ArgumentOutOfRangeException(nameof(stars));
            }

            if (moves < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(moves));
            }

            var best = BestFor(index);
            if (best == null)
            {
                best = new LevelProgress { index = index, bestStars = stars, bestMoves = moves };
                Array.Resize(ref levels, levels.Length + 1);
                levels[levels.Length - 1] = best;
            }
            else
            {
                best.bestStars = Math.Max(best.bestStars, stars);
                best.bestMoves = Math.Min(best.bestMoves, moves);
            }

            highestUnlockedLevel = Math.Min(levelCount, Math.Max(highestUnlockedLevel, index + 1));
            totalLevelsCompleted = levels.Length;
        }
    }
}
