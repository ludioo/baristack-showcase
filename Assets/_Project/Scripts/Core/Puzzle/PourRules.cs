using System;

namespace Baristack.Core.Puzzle
{
    /// <summary>Validates pours without mutating the board.</summary>
    public static class PourRules
    {
        /// <summary>
        /// Tries a pour from <paramref name="from"/> to <paramref name="to"/>.
        /// On success, returns a <see cref="Move"/> that transfers all contiguous same-drink top layers that fit.
        /// Does not mutate <paramref name="board"/>.
        /// </summary>
        public static PourResult TryPour(Board board, int from, int to)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (from == to)
            {
                return PourResult.Fail(RejectReason.SameCup);
            }

            if (from < 0 || from >= board.CupCount || to < 0 || to >= board.CupCount)
            {
                throw new ArgumentOutOfRangeException(from < 0 || from >= board.CupCount ? nameof(from) : nameof(to));
            }

            var source = board.GetCup(from);
            var target = board.GetCup(to);

            if (source.IsEmpty)
            {
                return PourResult.Fail(RejectReason.SourceEmpty);
            }

            if (target.IsFull)
            {
                return PourResult.Fail(RejectReason.TargetFull);
            }

            var drink = source.Top;
            if (!target.IsEmpty && target.Top != drink)
            {
                return PourResult.Fail(RejectReason.TopMismatch);
            }

            var contiguous = source.ContiguousTopCount();
            var amount = contiguous;
            if (amount > target.FreeSpace)
            {
                amount = target.FreeSpace;
            }

            if (amount <= 0)
            {
                return PourResult.Fail(RejectReason.TargetFull);
            }

            return PourResult.Success(new Move(from, to, amount, drink));
        }
    }
}
