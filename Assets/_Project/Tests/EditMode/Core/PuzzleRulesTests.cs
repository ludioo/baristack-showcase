using Baristack.Core.Puzzle;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    public sealed class PuzzleRulesTests
    {
        private const byte Coffee = 1;
        private const byte Matcha = 2;
        private const byte Taro = 3;

        [Test]
        public void TryPour_SameCup_Rejects()
        {
            var board = BoardOf(
                Cup(Coffee, Coffee),
                Cup());
            var result = PourRules.TryPour(board, 0, 0);
            Assert.That(result.Ok, Is.False);
            Assert.That(result.Reason, Is.EqualTo(RejectReason.SameCup));
            AssertBoardUnchanged(board, BoardOf(Cup(Coffee, Coffee), Cup()));
        }

        [Test]
        public void TryPour_EmptySource_Rejects()
        {
            var board = BoardOf(Cup(), Cup(Coffee));
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.False);
            Assert.That(result.Reason, Is.EqualTo(RejectReason.SourceEmpty));
        }

        [Test]
        public void TryPour_FullTarget_Rejects()
        {
            var board = BoardOf(
                Cup(Coffee),
                Cup(Matcha, Matcha, Matcha, Matcha));
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.False);
            Assert.That(result.Reason, Is.EqualTo(RejectReason.TargetFull));
        }

        [Test]
        public void TryPour_TopMismatch_Rejects()
        {
            var board = BoardOf(
                Cup(Coffee),
                Cup(Matcha));
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.False);
            Assert.That(result.Reason, Is.EqualTo(RejectReason.TopMismatch));
            AssertBoardUnchanged(board, BoardOf(Cup(Coffee), Cup(Matcha)));
        }

        [Test]
        public void TryPour_IntoEmpty_MovesContiguousTop()
        {
            var board = BoardOf(
                Cup(Matcha, Coffee, Coffee),
                Cup());
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.True);
            Assert.That(result.Move.Amount, Is.EqualTo(2));
            Assert.That(result.Move.Drink, Is.EqualTo(Coffee));
            board.Apply(result.Move);
            Assert.That(board.GetCup(0).Count, Is.EqualTo(1));
            Assert.That(board.GetCup(0).Top, Is.EqualTo(Matcha));
            Assert.That(board.GetCup(1).Count, Is.EqualTo(2));
            Assert.That(board.GetCup(1).Top, Is.EqualTo(Coffee));
        }

        [Test]
        public void TryPour_Partial_OnlyOneOfThreeFits()
        {
            var board = BoardOf(
                Cup(Coffee, Coffee, Coffee),
                Cup(Coffee, Coffee, Coffee));
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.True);
            Assert.That(result.Move.Amount, Is.EqualTo(1));
            board.Apply(result.Move);
            Assert.That(board.GetCup(0).Count, Is.EqualTo(2));
            Assert.That(board.GetCup(1).IsFull, Is.True);
            Assert.That(board.GetCup(1).IsComplete, Is.True);
        }

        [Test]
        public void TryPour_MultiLayer_SameDrinkAllFit()
        {
            var board = BoardOf(
                Cup(Coffee, Coffee, Coffee),
                Cup(Coffee));
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.True);
            Assert.That(result.Move.Amount, Is.EqualTo(3));
            board.Apply(result.Move);
            Assert.That(board.GetCup(0).IsEmpty, Is.True);
            Assert.That(board.GetCup(1).IsComplete, Is.True);
        }

        [Test]
        public void TryPour_DoesNotMutateBoard()
        {
            var board = BoardOf(Cup(Coffee, Coffee), Cup());
            var before = board.Clone();
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.True);
            Assert.That(board.EqualsBoard(before), Is.True);
        }

        [Test]
        public void Apply_ThenUndo_RestoresExactly()
        {
            var board = BoardOf(Cup(Matcha, Coffee, Coffee), Cup());
            var snapshot = board.Clone();
            var result = PourRules.TryPour(board, 0, 1);
            board.Apply(result.Move);
            board.Undo(result.Move);
            Assert.That(board.EqualsBoard(snapshot), Is.True);
        }

        [Test]
        public void WinChecker_AllEmptyOrComplete_IsWon()
        {
            var board = BoardOf(
                Cup(Coffee, Coffee, Coffee, Coffee),
                Cup(),
                Cup(Matcha, Matcha, Matcha, Matcha));
            Assert.That(WinChecker.IsWon(board), Is.True);
        }

        [Test]
        public void WinChecker_MixedCup_NotWon()
        {
            var board = BoardOf(
                Cup(Coffee, Matcha, Coffee, Coffee),
                Cup());
            Assert.That(WinChecker.IsWon(board), Is.False);
        }

        [Test]
        public void WinChecker_PartialSingleDrink_NotWon()
        {
            var board = BoardOf(Cup(Coffee, Coffee), Cup());
            Assert.That(WinChecker.IsWon(board), Is.False);
        }

        [Test]
        public void Cup_IsComplete_RequiresFull()
        {
            var cup = Cup(Coffee, Coffee, Coffee);
            Assert.That(cup.IsComplete, Is.False);
            Assert.That(Cup(Coffee, Coffee, Coffee, Coffee).IsComplete, Is.True);
        }

        [Test]
        public void Cup_ContiguousTopCount_StopsAtColorChange()
        {
            var cup = Cup(Matcha, Coffee, Coffee, Coffee);
            Assert.That(cup.ContiguousTopCount(), Is.EqualTo(3));
        }

        [Test]
        public void UndoStack_PushPop_RestoresBoard()
        {
            var board = BoardOf(Cup(Coffee, Coffee), Cup());
            var undo = new UndoStack();
            var result = PourRules.TryPour(board, 0, 1);
            board.Apply(result.Move);
            undo.Push(result.Move);
            Assert.That(undo.TryPop(board, out _), Is.True);
            Assert.That(board.GetCup(0).Count, Is.EqualTo(2));
            Assert.That(board.GetCup(1).IsEmpty, Is.True);
            Assert.That(undo.Count, Is.EqualTo(0));
        }

        [Test]
        public void UndoStack_PopEmpty_ReturnsFalse()
        {
            var board = BoardOf(Cup(Coffee), Cup());
            var undo = new UndoStack();
            Assert.That(undo.TryPop(board, out _), Is.False);
        }

        [Test]
        public void UndoStack_Clear_EmptiesWithoutTouchingBoard()
        {
            var board = BoardOf(Cup(Coffee), Cup());
            var undo = new UndoStack();
            var result = PourRules.TryPour(board, 0, 1);
            board.Apply(result.Move);
            undo.Push(result.Move);
            undo.Clear();
            Assert.That(undo.Count, Is.EqualTo(0));
            Assert.That(board.GetCup(1).Count, Is.EqualTo(1));
        }

        [Test]
        public void Board_Clone_IsIndependent()
        {
            var board = BoardOf(Cup(Coffee), Cup());
            var clone = board.Clone();
            var result = PourRules.TryPour(board, 0, 1);
            board.Apply(result.Move);
            Assert.That(clone.GetCup(0).Count, Is.EqualTo(1));
            Assert.That(clone.GetCup(1).IsEmpty, Is.True);
        }

        [Test]
        public void TryPour_OutOfRange_Throws()
        {
            var board = BoardOf(Cup(Coffee), Cup());
            Assert.Throws<System.ArgumentOutOfRangeException>(() => PourRules.TryPour(board, -1, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => PourRules.TryPour(board, 0, 2));
        }

        [Test]
        public void UndoStack_AfterTenSeededRandomValidMoves_RestoresExactly()
        {
            var board = BoardOf(
                Cup(Coffee, Matcha, Coffee, Taro),
                Cup(Taro, Matcha, Matcha, Coffee),
                Cup(Matcha, Coffee, Taro, Matcha),
                Cup(),
                Cup());
            var start = board.Clone();
            var undo = new UndoStack();
            var rng = new System.Random(20261127);
            var applied = 0;
            var guard = 0;

            while (applied < 10 && guard < 5000)
            {
                guard++;
                var from = rng.Next(board.CupCount);
                var to = rng.Next(board.CupCount);
                var result = PourRules.TryPour(board, from, to);
                if (!result.Ok)
                {
                    continue;
                }

                board.Apply(result.Move);
                undo.Push(result.Move);
                applied++;
            }

            Assert.That(applied, Is.EqualTo(10), "Could not find 10 valid moves with seed.");
            Assert.That(undo.Count, Is.EqualTo(10));

            while (undo.TryPop(board, out _))
            {
            }

            Assert.That(board.EqualsBoard(start), Is.True);
        }

        [Test]
        public void TryPour_SingleLayerOntoMatchingTop()
        {
            var board = BoardOf(Cup(Taro, Coffee), Cup(Coffee, Coffee));
            var result = PourRules.TryPour(board, 0, 1);
            Assert.That(result.Ok, Is.True);
            Assert.That(result.Move.Amount, Is.EqualTo(1));
            Assert.That(result.Move.Drink, Is.EqualTo(Coffee));
        }

        private static Cup Cup(params byte[] layers)
        {
            return new Cup(4, layers);
        }

        private static Board BoardOf(params Cup[] cups)
        {
            return new Board(cups);
        }

        private static void AssertBoardUnchanged(Board actual, Board expected)
        {
            Assert.That(actual.EqualsBoard(expected), Is.True);
        }
    }
}
