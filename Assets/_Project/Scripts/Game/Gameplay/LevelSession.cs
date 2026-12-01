using System;
using Baristack.Core.Economy;
using Baristack.Core.Levels;
using Baristack.Core.Puzzle;
using Baristack.Core.Solver;
using Unity.Profiling;

namespace Baristack.Game.Gameplay
{
    /// <summary>Presenter around Core board / undo / moves for one level.</summary>
    public sealed class LevelSession
    {
        private static readonly ProfilerMarker PourMarker = new ProfilerMarker("Baristack.Pour");

        private Board _board;
        private readonly UndoStack _undo = new UndoStack();
        private LevelDefinition _level;
        private int _selected = -1;
        private bool _inputLocked;

        public event Action<int> CupSelected;
        public event Action CupDeselected;
        public event Action<Move> PourApplied;
        public event Action<int, RejectReason> PourRejected;
        public event Action LevelWon;
        public event Action BoardReset;
        public event Action MovesChanged;
        public event Action StuckChanged;

        public Board Board => _board;
        public LevelDefinition Level => _level;
        public int Moves { get; private set; }
        public int Attempt { get; private set; }
        public bool UsedExtraCup { get; private set; }
        public bool CanUseExtraCup => _board != null && _board.CupCount < 12 && !UsedExtraCup && !IsWon && !_inputLocked;
        public int SelectedIndex => _selected;
        public bool InputLocked => _inputLocked;
        public bool IsWon { get; private set; }
        public int Stars { get; private set; }
        public bool IsStuck { get; private set; }
        public bool CanUndo => _undo.Count > 0 && !IsWon && !_inputLocked;

        public void Load(LevelDefinition level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            _level = level;
            _board = LevelBoardFactory.CreateBoard(level);
            _undo.Clear();
            Moves = 0;
            Attempt++;
            UsedExtraCup = false;
            _selected = -1;
            _inputLocked = false;
            IsWon = false;
            Stars = 0;
            RefreshStuck();
            BoardReset?.Invoke();
            MovesChanged?.Invoke();
        }

        public void SetInputLocked(bool locked)
        {
            _inputLocked = locked;
        }

        public void OnCupTapped(int index)
        {
            if (_inputLocked || IsWon || _board == null)
            {
                return;
            }

            if (index < 0 || index >= _board.CupCount)
            {
                return;
            }

            if (_selected < 0)
            {
                if (_board.GetCup(index).IsEmpty)
                {
                    PourRejected?.Invoke(index, RejectReason.SourceEmpty);
                    return;
                }

                _selected = index;
                CupSelected?.Invoke(index);
                return;
            }

            if (_selected == index)
            {
                _selected = -1;
                CupDeselected?.Invoke();
                return;
            }

            using var sample = PourMarker.Auto();
            var result = PourRules.TryPour(_board, _selected, index);
            if (!result.Ok)
            {
                PourRejected?.Invoke(index, result.Reason);
                return;
            }

            _selected = -1;
            CupDeselected?.Invoke();
            _board.Apply(result.Move);
            _undo.Push(result.Move);
            Moves++;
            MovesChanged?.Invoke();
            _inputLocked = true;
            PourApplied?.Invoke(result.Move);

            if (WinChecker.IsWon(_board))
            {
                IsWon = true;
                Stars = StarRating.For(Moves, _level.Par);
                LevelWon?.Invoke();
            }
            else
            {
                RefreshStuck();
            }
        }

        /// <summary>Returns input to the source-selection state without changing the board.</summary>
        public bool ClearSelection()
        {
            if (_selected < 0)
            {
                return false;
            }

            _selected = -1;
            CupDeselected?.Invoke();
            return true;
        }

        public void Undo()
        {
            if (_inputLocked || IsWon || _undo.Count == 0)
            {
                return;
            }

            if (_undo.TryPop(_board, out _))
            {
                Moves = Moves > 0 ? Moves - 1 : 0;
                _selected = -1;
                CupDeselected?.Invoke();
                MovesChanged?.Invoke();
                BoardReset?.Invoke();
                RefreshStuck();
            }
        }

        /// <summary>Uses the attempt's reward without changing the undo stack or drinking layers.</summary>
        public bool TryAddExtraCup()
        {
            if (!CanUseExtraCup)
            {
                return false;
            }

            ClearSelection();
            _board.AppendEmptyCup();
            UsedExtraCup = true;
            BoardReset?.Invoke();
            RefreshStuck();
            return true;
        }

        public void Restart()
        {
            if (_level == null)
            {
                return;
            }

            Load(_level);
        }

        /// <summary>Applies a move without animation (tests / solver playback).</summary>
        public bool TryApplyMoveDirect(Move move)
        {
            if (_board == null || IsWon)
            {
                return false;
            }

            var result = PourRules.TryPour(_board, move.From, move.To);
            if (!result.Ok)
            {
                return false;
            }

            _board.Apply(result.Move);
            _undo.Push(result.Move);
            Moves++;
            MovesChanged?.Invoke();
            RefreshStuck();
            if (WinChecker.IsWon(_board))
            {
                IsWon = true;
                Stars = StarRating.For(Moves, _level.Par);
                LevelWon?.Invoke();
            }

            return true;
        }

        /// <summary>Solves the current board with BFS and applies moves directly (PlayMode tests).</summary>
        public void ApplySolverSolution()
        {
            var solve = BfsSolver.Solve(_board.Clone(), LevelValidator.DefaultMaxNodes);
            if (!solve.Solvable)
            {
                return;
            }

            for (var i = 0; i < solve.Moves.Length; i++)
            {
                if (!TryApplyMoveDirect(solve.Moves[i]))
                {
                    break;
                }
            }
        }

        private void RefreshStuck()
        {
            if (IsWon || _board == null)
            {
                IsStuck = false;
                StuckChanged?.Invoke();
                return;
            }

            var any = false;
            for (var from = 0; from < _board.CupCount && !any; from++)
            {
                for (var to = 0; to < _board.CupCount; to++)
                {
                    if (PourRules.TryPour(_board, from, to).Ok)
                    {
                        any = true;
                        break;
                    }
                }
            }

            IsStuck = !any;
            StuckChanged?.Invoke();
        }
    }
}
