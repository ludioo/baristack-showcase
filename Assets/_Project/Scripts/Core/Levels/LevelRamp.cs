using System;

namespace Baristack.Core.Levels
{
    /// <summary>Difficulty requirements for the generated portion of the shipped catalog.</summary>
    public static class LevelRamp
    {
        /// <summary>Starting seed for the default content batch.</summary>
        public const int BaseSeed = 20261127;

        /// <summary>Number of levels in the shipped catalog.</summary>
        public const int LevelCount = 30;

        /// <summary>Two empty cups are available on every generated board.</summary>
        public const int EmptyCups = 2;

        /// <summary>Returns the par band and editorial difficulty tag for an index from 4 to 30.</summary>
        public static (int Drinks, int ParMin, int ParMax, string Difficulty) For(int index)
        {
            return index switch
            {
                >= 4 and <= 8 => (3, 5, 9, "easy"),
                >= 9 and <= 11 => (4, 8, 13, "easy"),
                >= 12 and <= 14 => (4, 8, 13, "medium"),
                >= 15 and <= 20 => (5, 11, 17, "medium"),
                >= 21 and <= 23 => (6, 14, 22, "medium"),
                >= 24 and <= 26 => (6, 14, 22, "hard"),
                >= 27 and <= 30 => (7, 18, 28, "hard"),
                _ => throw new ArgumentOutOfRangeException(nameof(index), "Generated levels use indexes 4–30."),
            };
        }
    }
}
