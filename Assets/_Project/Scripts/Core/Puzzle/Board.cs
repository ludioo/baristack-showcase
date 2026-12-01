using System;

namespace Baristack.Core.Puzzle
{
    /// <summary>Ordered set of cups that form a puzzle board.</summary>
    public sealed class Board
    {
        private Cup[] _cups;

        /// <summary>Creates a board from cups that share the same capacity.</summary>
        public Board(Cup[] cups)
        {
            if (cups == null)
            {
                throw new ArgumentNullException(nameof(cups));
            }

            if (cups.Length == 0)
            {
                throw new ArgumentException("Board needs at least one cup.", nameof(cups));
            }

            var capacity = cups[0].Capacity;
            for (var i = 0; i < cups.Length; i++)
            {
                if (cups[i] == null)
                {
                    throw new ArgumentException("Cup cannot be null.", nameof(cups));
                }

                if (cups[i].Capacity != capacity)
                {
                    throw new ArgumentException("All cups must share the same capacity.", nameof(cups));
                }
            }

            _cups = new Cup[cups.Length];
            for (var i = 0; i < cups.Length; i++)
            {
                _cups[i] = cups[i];
            }
        }

        /// <summary>Shared cup capacity.</summary>
        public int Capacity => _cups[0].Capacity;

        /// <summary>Number of cups.</summary>
        public int CupCount => _cups.Length;

        /// <summary>Cup at index.</summary>
        public Cup GetCup(int index)
        {
            if (index < 0 || index >= _cups.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }

            return _cups[index];
        }

        /// <summary>Appends an empty cup without moving indices referenced by undo history.</summary>
        public void AppendEmptyCup()
        {
            var cup = new Cup(Capacity);
            Array.Resize(ref _cups, _cups.Length + 1);
            _cups[_cups.Length - 1] = cup;
        }

        /// <summary>Deep-clones every cup.</summary>
        public Board Clone()
        {
            var clones = new Cup[_cups.Length];
            for (var i = 0; i < _cups.Length; i++)
            {
                clones[i] = _cups[i].Clone();
            }

            return new Board(clones);
        }

        /// <summary>True when every cup matches the other board layer-for-layer.</summary>
        public bool EqualsBoard(Board other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other));
            }

            if (_cups.Length != other._cups.Length)
            {
                return false;
            }

            for (var i = 0; i < _cups.Length; i++)
            {
                if (!_cups[i].LayersEqual(other._cups[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Applies a validated move (pops from source, pushes onto target).</summary>
        public void Apply(Move move)
        {
            ValidateMoveIndices(move);
            var from = _cups[move.From];
            var to = _cups[move.To];
            from.Pop(move.Drink, move.Amount);
            to.Push(move.Drink, move.Amount);
        }

        /// <summary>Exact inverse of <see cref="Apply"/>.</summary>
        public void Undo(Move move)
        {
            ValidateMoveIndices(move);
            var from = _cups[move.From];
            var to = _cups[move.To];
            to.Pop(move.Drink, move.Amount);
            from.Push(move.Drink, move.Amount);
        }

        private void ValidateMoveIndices(Move move)
        {
            if (move.From < 0 || move.From >= _cups.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(move), "From index out of range.");
            }

            if (move.To < 0 || move.To >= _cups.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(move), "To index out of range.");
            }

            if (move.Amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(move), "Amount must be positive.");
            }

            if (move.Drink == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(move), "Drink cannot be empty.");
            }
        }
    }
}
