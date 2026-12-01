namespace Baristack.Core.Puzzle
{
    /// <summary>Outcome of <see cref="PourRules.TryPour"/>.</summary>
    public readonly struct PourResult
    {
        /// <summary>True when the pour is legal.</summary>
        public bool Ok { get; }

        /// <summary>Reject reason when <see cref="Ok"/> is false; otherwise <see cref="RejectReason.None"/>.</summary>
        public RejectReason Reason { get; }

        /// <summary>The move to apply when <see cref="Ok"/> is true; otherwise default.</summary>
        public Move Move { get; }

        /// <summary>Creates a result.</summary>
        public PourResult(bool ok, RejectReason reason, Move move)
        {
            Ok = ok;
            Reason = reason;
            Move = move;
        }

        /// <summary>Successful pour.</summary>
        public static PourResult Success(Move move)
        {
            return new PourResult(true, RejectReason.None, move);
        }

        /// <summary>Rejected pour.</summary>
        public static PourResult Fail(RejectReason reason)
        {
            return new PourResult(false, reason, default);
        }
    }
}
