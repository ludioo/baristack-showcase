using System;
using Baristack.Core.Puzzle;

namespace Baristack.Core.Solver
{
    /// <summary>Returns the next best move from the BFS solver, if any.</summary>
    public static class HintProvider
    {
        /// <summary>
        /// Solves from <paramref name="board"/> with <paramref name="maxNodes"/> and returns the first move.
        /// Returns false when unsolvable, capped, or already won.
        /// </summary>
        public static bool TryGetHint(Board board, int maxNodes, out Move hint)
            => TryGetHint(board, maxNodes, out hint, out _);

        /// <summary>Reports whether a missing hint exhausted the search budget.</summary>
        public static bool TryGetHint(Board board, int maxNodes, out Move hint, out bool hitCap)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var result = BfsSolver.Solve(board, maxNodes);
            hitCap = result.HitCap;
            if (!result.Solvable || result.Moves.Length == 0)
            {
                hint = default;
                return false;
            }

            hint = result.Moves[0];
            return true;
        }
    }
}
