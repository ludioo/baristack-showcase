namespace Baristack.Core.Puzzle
{
    /// <summary>Why <see cref="PourRules.TryPour"/> rejected a pour.</summary>
    public enum RejectReason
    {
        None = 0,
        SameCup = 1,
        SourceEmpty = 2,
        TargetFull = 3,
        TopMismatch = 4,
    }
}
