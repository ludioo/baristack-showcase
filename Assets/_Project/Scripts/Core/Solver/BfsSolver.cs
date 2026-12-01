using System;
using System.Collections.Generic;
using Baristack.Core.Puzzle;

namespace Baristack.Core.Solver
{
    /// <summary>Breadth-first solver with canonical visited set and useless-move pruning.</summary>
    public static class BfsSolver
    {
        /// <summary>
        /// Finds a shortest solution when it finishes before <paramref name="maxNodes"/>.
        /// </summary>
        public static SolveResult Solve(Board board, int maxNodes)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (maxNodes <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxNodes));
            }

            if (WinChecker.IsWon(board))
            {
                return new SolveResult(true, Array.Empty<Move>(), 0, false);
            }

            var start = board.Clone();
            var visited = new HashSet<string>();
            var queue = new Queue<Node>();
            var packedCups = board.Capacity <= sizeof(uint) ? new uint[board.CupCount] : null;
            var signatures = packedCups != null ? new uint[packedCups.Length] : null;
            var keyBuffer = signatures != null ? new char[signatures.Length * 2] : null;
            if (signatures != null)
            {
                BoardState.CopyPackedCups(start, signatures);
            }

            visited.Add(signatures == null ? BoardState.CanonicalKey(start) : BoardState.CanonicalKey(signatures, keyBuffer));
            queue.Enqueue(new Node(start, null, default, 0));

            var nodesExpanded = 0;
            var hitCap = false;

            while (queue.Count > 0)
            {
                if (nodesExpanded >= maxNodes)
                {
                    hitCap = true;
                    break;
                }

                var node = queue.Dequeue();
                nodesExpanded++;

                var current = node.Board;
                var cupCount = current.CupCount;
                if (packedCups != null)
                {
                    BoardState.CopyPackedCups(current, packedCups);
                }

                for (var from = 0; from < cupCount; from++)
                {
                    var source = current.GetCup(from);
                    if (source.IsEmpty || source.IsComplete)
                    {
                        continue;
                    }

                    for (var to = 0; to < cupCount; to++)
                    {
                        if (from == to)
                        {
                            continue;
                        }

                        var target = current.GetCup(to);
                        if (IsUselessWholeMonoIntoEmpty(source, target))
                        {
                            continue;
                        }

                        var pour = PourRules.TryPour(current, from, to);
                        if (!pour.Ok)
                        {
                            continue;
                        }

                        if (signatures != null)
                        {
                            WriteCandidate(packedCups, signatures, pour.Move, source.Count, target.Count);
                            if (!visited.Add(BoardState.CanonicalKey(signatures, keyBuffer)))
                            {
                                continue;
                            }
                        }

                        var next = current.Clone();
                        next.Apply(pour.Move);
                        if (signatures == null && !visited.Add(BoardState.CanonicalKey(next)))
                        {
                            continue;
                        }

                        var child = new Node(next, node, pour.Move, node.Depth + 1);
                        if (WinChecker.IsWon(next))
                        {
                            return new SolveResult(true, Reconstruct(child), nodesExpanded, false);
                        }

                        queue.Enqueue(child);
                    }
                }
            }

            return new SolveResult(false, Array.Empty<Move>(), nodesExpanded, hitCap);
        }

        private static void WriteCandidate(uint[] cups, uint[] signatures, Move move, int sourceCount, int targetCount)
        {
            Array.Copy(cups, signatures, cups.Length);
            var keptLayers = sourceCount - move.Amount;
            signatures[move.From] &= (1u << (keptLayers * 8)) - 1u;
            var target = signatures[move.To];
            for (var layer = 0; layer < move.Amount; layer++)
            {
                target |= (uint)move.Drink << ((targetCount + layer) * 8);
            }

            signatures[move.To] = target;
        }

        private static bool IsUselessWholeMonoIntoEmpty(Cup source, Cup target)
        {
            if (!target.IsEmpty)
            {
                return false;
            }

            // Whole cup is one drink and would move entirely into an empty cup — no progress.
            return source.ContiguousTopCount() == source.Count;
        }

        private static Move[] Reconstruct(Node goal)
        {
            var stack = new Stack<Move>();
            for (var n = goal; n.Parent != null; n = n.Parent)
            {
                stack.Push(n.MoveFromParent);
            }

            var moves = new Move[stack.Count];
            var i = 0;
            while (stack.Count > 0)
            {
                moves[i++] = stack.Pop();
            }

            return moves;
        }

        private sealed class Node
        {
            public Node(Board board, Node parent, Move moveFromParent, int depth)
            {
                Board = board;
                Parent = parent;
                MoveFromParent = moveFromParent;
                Depth = depth;
            }

            public Board Board { get; }
            public Node Parent { get; }
            public Move MoveFromParent { get; }
            public int Depth { get; }
        }
    }
}
