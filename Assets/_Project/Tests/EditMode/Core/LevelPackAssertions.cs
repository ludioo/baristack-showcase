using System.Collections.Generic;
using System.Globalization;
using Baristack.Core.Levels;
using Baristack.Core.Solver;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    internal sealed class LevelPackAssertions
    {
        private readonly HashSet<string> _keys = new HashSet<string>();
        private int _previousDrinkCount;
        private int _previousPar;

        internal void Verify(LevelDefinition level, int index)
        {
            Assert.That(level.Index, Is.EqualTo(index));
            Assert.That(level.Id, Is.EqualTo("L" + index.ToString("000", CultureInfo.InvariantCulture)));

            var result = LevelValidator.Validate(level);
            Assert.That(result.Ok, Is.True, level.Id + ": " + result.Error);
            Assert.That(_keys.Add(BoardState.CanonicalKey(LevelBoardFactory.CreateBoard(level))), Is.True,
                level.Id + " duplicates an earlier board.");

            var drinks = new HashSet<byte>();
            var empty = 0;
            foreach (var cup in level.Cups)
            {
                if (cup.Length == 0)
                {
                    empty++;
                }

                drinks.UnionWith(cup);
            }

            Assert.That(empty, Is.EqualTo(2), level.Id);
            Assert.That(drinks.Count == _previousDrinkCount && level.Par == _previousPar, Is.False,
                level.Id + " repeats the previous level's drink count and par.");

            if (index > 3)
            {
                var band = LevelRamp.For(index);
                Assert.That(drinks.Count, Is.EqualTo(band.Drinks), level.Id);
                Assert.That(level.Par, Is.InRange(band.ParMin, band.ParMax), level.Id);
                Assert.That(level.Difficulty, Is.EqualTo(band.Difficulty), level.Id);
                Assert.That(level.Source, Is.EqualTo("generator-v1"), level.Id);
                var seedBase = LevelRamp.BaseSeed + index * 1000;
                Assert.That(level.Seed, Is.InRange(seedBase, seedBase + 99), level.Id);
            }
            else
            {
                Assert.That(level.Source, Is.EqualTo("handmade"), level.Id);
                Assert.That(level.Seed, Is.Zero, level.Id);
            }

            _previousDrinkCount = drinks.Count;
            _previousPar = level.Par;
        }
    }
}
