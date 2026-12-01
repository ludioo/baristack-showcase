using System;
using System.Collections.Generic;
using System.Diagnostics;
using Baristack.Core.Levels;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    public sealed class LevelGeneratorTests
    {
        private static IEnumerable<int> Seeds
        {
            get
            {
                for (var seed = 0; seed < 50; seed++)
                {
                    yield return seed;
                }
            }
        }

        [TestCaseSource(nameof(Seeds))]
        public void GeneratedBoard_ValidatesAndFitsBand(int seed)
        {
            var drinks = 3 + seed % 3;
            var min = drinks * 3 - 4;
            var max = min + drinks + 1;
            var level = LevelGenerator.Generate(drinks, 2, 4, seed, min, max, 30);

            Assert.That(level.Par, Is.InRange(min, max));
            Assert.That(level.Seed, Is.EqualTo(seed));
            Assert.That(level.Cups.Length, Is.EqualTo(drinks + 2));
            var validation = LevelValidator.Validate(level);
            Assert.That(validation.Ok, Is.True, validation.Error);
        }

        [Test]
        public void ImpossibleBand_ReportsExhaustion()
        {
            var error = Assert.Throws<InvalidOperationException>(
                () => LevelGenerator.Generate(3, 2, 4, 42, 1, 1, 2));
            Assert.That(error.Message, Does.Contain("Seed 42").And.Contain("after 2 attempts"));
        }

        [Test, Explicit("Run the production-sized band separately and record the timings.")]
        public void SevenDrinkSmoke()
        {
            var timer = Stopwatch.StartNew();
            var level = LevelGenerator.Generate(7, 2, 4, 270031, 18, 28, 4);
            TestContext.Progress.WriteLine($"Seven drinks: seed {level.Seed}, par {level.Par}, elapsed {timer.Elapsed}.");
            Assert.That(level.Par, Is.InRange(18, 28));
            Assert.That(level.ParIsOptimal, Is.True);
        }
    }
}
