using Baristack.Core.Puzzle;
using Baristack.Core.Solver;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    public sealed class SolverTests
    {
        private const byte A = 1;
        private const byte B = 2;
        private const byte C = 3;

        [Test]
        public void Solve_AlreadyWon_ReturnsEmptyPath()
        {
            var board = BoardOf(
                Cup(A, A, A, A),
                Cup(),
                Cup(B, B, B, B));
            var result = BfsSolver.Solve(board, 1000);
            Assert.That(result.Solvable, Is.True);
            Assert.That(result.Moves.Length, Is.EqualTo(0));
            Assert.That(result.HitCap, Is.False);
        }

        [Test]
        public void Solve_HandPar1_OnePourToComplete()
        {
            // Pour cup1 (3×B) onto cup2 (1×B) → win. Par = 1.
            var board = BoardOf(
                Cup(A, A, A, A),
                Cup(B, B, B),
                Cup(B),
                Cup());
            var result = BfsSolver.Solve(board, 10000);
            Assert.That(result.Solvable, Is.True);
            Assert.That(result.Moves.Length, Is.EqualTo(1));
            Assert.That(result.HitCap, Is.False);
            ApplyAll(board, result.Moves);
            Assert.That(WinChecker.IsWon(board), Is.True);
        }

        [Test]
        public void Solve_HandPar2_TwoPours()
        {
            // Pour 0→2 and 1→3. Par = 2.
            var board = BoardOf(
                Cup(A, A, A),
                Cup(B, B, B),
                Cup(A),
                Cup(B),
                Cup());
            var result = BfsSolver.Solve(board, 50000);
            Assert.That(result.Solvable, Is.True);
            Assert.That(result.Moves.Length, Is.EqualTo(2));
            ApplyAll(board, result.Moves);
            Assert.That(WinChecker.IsWon(board), Is.True);
        }

        [Test]
        public void Solve_HandPar2_AlternateBoard()
        {
            // Pour C0→C2 (2×B), then C0→C1 (2×A). Par = 2.
            var board = BoardOf(
                Cup(A, A, B, B),
                Cup(A, A),
                Cup(B, B),
                Cup());
            var result = BfsSolver.Solve(board, 100000);
            Assert.That(result.Solvable, Is.True);
            Assert.That(result.Moves.Length, Is.EqualTo(2));
            ApplyAll(board, result.Moves);
            Assert.That(WinChecker.IsWon(board), Is.True);
        }

        [Test]
        public void Solve_UnsolvableStuck_ReturnsFalse()
        {
            var board = BoardOf(
                Cup(A, A, A, B),
                Cup(B, B, B, A),
                Cup(C, C, C, C));
            var result = BfsSolver.Solve(board, 50000);
            Assert.That(result.Solvable, Is.False);
            Assert.That(result.HitCap, Is.False);
        }

        [Test]
        public void Solve_TinyCap_HitCapTrue()
        {
            var board = BoardOf(
                Cup(A, A, B, B),
                Cup(B, B, A, A),
                Cup(),
                Cup());
            var result = BfsSolver.Solve(board, 1);
            Assert.That(result.HitCap, Is.True);
            Assert.That(result.NodesExpanded, Is.LessThanOrEqualTo(1));
        }

        [Test]
        public void Solve_IsDeterministic()
        {
            var board = BoardOf(
                Cup(A, A, B, B),
                Cup(A, A),
                Cup(B, B),
                Cup());
            var a = BfsSolver.Solve(board.Clone(), 100000);
            var b = BfsSolver.Solve(board.Clone(), 100000);
            Assert.That(a.Solvable, Is.EqualTo(b.Solvable));
            Assert.That(a.Moves.Length, Is.EqualTo(b.Moves.Length));
            for (var i = 0; i < a.Moves.Length; i++)
            {
                Assert.That(a.Moves[i].From, Is.EqualTo(b.Moves[i].From));
                Assert.That(a.Moves[i].To, Is.EqualTo(b.Moves[i].To));
                Assert.That(a.Moves[i].Amount, Is.EqualTo(b.Moves[i].Amount));
                Assert.That(a.Moves[i].Drink, Is.EqualTo(b.Moves[i].Drink));
            }
        }

        [Test]
        public void BoardState_CanonicalKey_IgnoresCupOrder()
        {
            var a = BoardOf(Cup(A, B), Cup(), Cup(B, A));
            var b = BoardOf(Cup(B, A), Cup(A, B), Cup());
            Assert.That(BoardState.CanonicalKey(a), Is.EqualTo(BoardState.CanonicalKey(b)));
        }

        [TestCase(4)]
        [TestCase(5)]
        public void Solve_HighDrinkIdsAndReversibleMoves_PreservesBoardAndFindsShortestPath(int capacity)
        {
            var first = new byte[capacity];
            var second = new byte[capacity];
            for (var layer = 0; layer < capacity - 1; layer++)
            {
                first[layer] = A;
                second[layer] = byte.MaxValue;
            }

            first[capacity - 1] = byte.MaxValue;
            second[capacity - 1] = A;
            var board = BoardOf(new Cup(capacity, first), new Cup(capacity, second),
                new Cup(capacity), new Cup(capacity));
            var original = board.Clone();

            var result = BfsSolver.Solve(board, 100);
            Assert.That(board.EqualsBoard(original), Is.True);
            Assert.That(result.Solvable, Is.True);
            Assert.That(result.Moves, Has.Length.EqualTo(3));

            foreach (var move in result.Moves)
            {
                board.Apply(move);
            }

            Assert.That(WinChecker.IsWon(board), Is.True);
        }

        [Test]
        public void HintProvider_ReturnsFirstMoveOfSolution()
        {
            var board = BoardOf(
                Cup(A, A, A, A),
                Cup(B, B, B),
                Cup(B),
                Cup());
            Move hint;
            var ok = HintProvider.TryGetHint(board, 10000, out hint);
            Assert.That(ok, Is.True);
            Assert.That(hint.From, Is.EqualTo(1));
            Assert.That(hint.To, Is.EqualTo(2));
        }

        [Test]
        public void HintProvider_Unsolvable_ReturnsFalse()
        {
            var board = BoardOf(
                Cup(A, A, A, B),
                Cup(B, B, B, A),
                Cup(C, C, C, C));
            Assert.That(HintProvider.TryGetHint(board, 50000, out _), Is.False);
        }

        [Test]
        [Category("Slow")]
        public void Solve_SevenDrinkSample_WithinTwoMillionNodes()
        {
            // 7 drinks × 4 + 2 empty = 9 cups. Scrambled but solvable.
            var board = BoardOf(
                Cup(1, 2, 3, 4),
                Cup(5, 6, 7, 1),
                Cup(2, 3, 4, 5),
                Cup(6, 7, 1, 2),
                Cup(3, 4, 5, 6),
                Cup(7, 1, 2, 3),
                Cup(4, 5, 6, 7),
                Cup(),
                Cup());
            var result = BfsSolver.Solve(board, 2_000_000);
            TestContext.WriteLine("NodesExpanded={0} Solvable={1} Moves={2} HitCap={3}",
                result.NodesExpanded, result.Solvable, result.Moves.Length, result.HitCap);
            Assert.That(result.HitCap, Is.False);
            Assert.That(result.Solvable, Is.True);
            Assert.That(result.NodesExpanded, Is.LessThanOrEqualTo(2_000_000));
            ApplyAll(board, result.Moves);
            Assert.That(WinChecker.IsWon(board), Is.True);
        }

        private static void ApplyAll(Board board, Move[] moves)
        {
            for (var i = 0; i < moves.Length; i++)
            {
                board.Apply(moves[i]);
            }
        }

        private static Cup Cup(params byte[] layers)
        {
            return new Cup(4, layers);
        }

        private static Board BoardOf(params Cup[] cups)
        {
            return new Board(cups);
        }
    }
}
