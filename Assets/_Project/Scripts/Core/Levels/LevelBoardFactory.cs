using System;
using Baristack.Core.Puzzle;

namespace Baristack.Core.Levels
{
    /// <summary>Builds a <see cref="Board"/> from a <see cref="LevelDefinition"/>.</summary>
    public static class LevelBoardFactory
    {
        /// <summary>Creates cups from the definition's byte arrays.</summary>
        public static Board CreateBoard(LevelDefinition level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            if (level.Cups == null || level.Cups.Length == 0)
            {
                throw new ArgumentException("Level has no cups.", nameof(level));
            }

            var cups = new Cup[level.Cups.Length];
            for (var i = 0; i < level.Cups.Length; i++)
            {
                var layers = level.Cups[i] ?? Array.Empty<byte>();
                cups[i] = new Cup(level.Capacity, layers);
            }

            return new Board(cups);
        }
    }
}
