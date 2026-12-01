using Baristack.Core.Puzzle;

namespace Baristack.Core.Solver
{
    /// <summary>Outcome of <see cref="BfsSolver.Solve"/>.</summary>
    public sealed class SolveResult
    {
        /// <summary>True when a solution was found within the node cap.</summary>
        public bool Solvable { get; }

        /// <summary>Shortest move sequence when solvable; otherwise empty.</summary>
        public Move[] Moves { get; }

        /// <summary>How many BFS nodes were expanded.</summary>
        public int NodesExpanded { get; }

        /// <summary>True when the search stopped because <c>maxNodes</c> was hit.</summary>
        public bool HitCap { get; }

        /// <summary>Creates a result.</summary>
        public SolveResult(bool solvable, Move[] moves, int nodesExpanded, bool hitCap)
        {
            Solvable = solvable;
            Moves = moves ?? System.Array.Empty<Move>();
            NodesExpanded = nodesExpanded;
            HitCap = hitCap;
        }
    }
}
