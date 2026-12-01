using System;

namespace Baristack.Core.Puzzle
{
    /// <summary>Win condition: every cup is empty or complete (full, single drink).</summary>
    public static class WinChecker
    {
        /// <summary>Returns true when the board is solved.</summary>
        public static bool IsWon(Board board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            for (var i = 0; i < board.CupCount; i++)
            {
                var cup = board.GetCup(i);
                if (cup.IsEmpty)
                {
                    continue;
                }

                if (!cup.IsComplete)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
