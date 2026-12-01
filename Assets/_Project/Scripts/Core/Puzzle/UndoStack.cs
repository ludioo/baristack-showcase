using System;
using System.Collections.Generic;

namespace Baristack.Core.Puzzle
{
    /// <summary>Stack of applied moves for unlimited free undo.</summary>
    public sealed class UndoStack
    {
        private readonly List<Move> _moves = new List<Move>();

        /// <summary>Number of undoable moves.</summary>
        public int Count => _moves.Count;

        /// <summary>Pushes a move that was just applied to the board.</summary>
        public void Push(Move move)
        {
            if (move.Amount <= 0 || move.Drink == 0)
            {
                throw new ArgumentException("Move is not valid for undo.", nameof(move));
            }

            _moves.Add(move);
        }

        /// <summary>
        /// Pops the last move and applies <see cref="Board.Undo"/> so the board matches the prior state.
        /// Returns false when the stack is empty.
        /// </summary>
        public bool TryPop(Board board, out Move move)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (_moves.Count == 0)
            {
                move = default;
                return false;
            }

            var last = _moves.Count - 1;
            move = _moves[last];
            _moves.RemoveAt(last);
            board.Undo(move);
            return true;
        }

        /// <summary>Clears all stored moves without touching the board.</summary>
        public void Clear()
        {
            _moves.Clear();
        }
    }
}
