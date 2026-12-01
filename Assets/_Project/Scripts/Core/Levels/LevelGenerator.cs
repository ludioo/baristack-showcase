using System;
using Baristack.Core.Solver;

namespace Baristack.Core.Levels
{
    /// <summary>Builds reproducible puzzle candidates with a solver-proven par.</summary>
    public static class LevelGenerator
    {
        /// <summary>Generates a level or throws when no candidate qualifies within the attempt limit.</summary>
        public static LevelDefinition Generate(
            int drinks, int emptyCups, int capacity, int seed, int parMin, int parMax, int maxAttempts)
        {
            if (drinks < 2 || drinks > DrinkIds.LemonTea)
            {
                throw new ArgumentOutOfRangeException(nameof(drinks), "Use between 2 and 8 drinks.");
            }

            if (emptyCups < 1 || emptyCups > 12 - drinks)
            {
                throw new ArgumentOutOfRangeException(nameof(emptyCups), "Use at least one empty cup and no more than 12 cups in total.");
            }

            if (capacity != 4)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be 4.");
            }

            if (parMin < 1 || parMax < parMin)
            {
                throw new ArgumentOutOfRangeException(nameof(parMin), "Use a positive par range in ascending order.");
            }

            if (maxAttempts < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxAttempts), "Use at least one attempt.");
            }

            var random = new Random(seed);
            var units = new byte[drinks * capacity];
            for (var i = 0; i < units.Length; i++)
            {
                units[i] = (byte)(i / capacity + 1);
            }

            var capped = 0;
            for (var attempt = 0; attempt < maxAttempts; attempt++)
            {
                for (var i = units.Length - 1; i > 0; i--)
                {
                    var from = random.Next(i + 1);
                    (units[i], units[from]) = (units[from], units[i]);
                }

                var cups = BuildCups(units, drinks, emptyCups, capacity, parMax);
                if (cups == null)
                {
                    continue;
                }

                var level = new LevelDefinition
                {
                    Capacity = capacity,
                    Cups = cups,
                    Seed = seed,
                    Source = "generator-v1",
                    Tutorial = string.Empty,
                };
                var result = BfsSolver.Solve(LevelBoardFactory.CreateBoard(level), LevelValidator.DefaultMaxNodes);
                if (result.HitCap)
                {
                    capped++;
                }

                var par = result.Moves.Length;
                if (!result.Solvable || result.HitCap || par < Math.Max(2, parMin) || par > parMax)
                {
                    continue;
                }

                level.Par = par;
                level.ParIsOptimal = true;
                return level;
            }

            throw new InvalidOperationException(
                $"Seed {seed}: no level with par {parMin}–{parMax} after {maxAttempts} attempts ({capped} solver caps).");
        }

        private static byte[][] BuildCups(byte[] units, int drinks, int emptyCups, int capacity, int parMax)
        {
            var cups = new byte[drinks + emptyCups][];
            var runs = 0;
            for (var i = 0; i < drinks; i++)
            {
                var offset = i * capacity;
                var cupRuns = 1;
                for (var layer = 1; layer < capacity; layer++)
                {
                    if (units[offset + layer - 1] != units[offset + layer])
                    {
                        cupRuns++;
                    }
                }

                if (cupRuns == 1)
                {
                    return null;
                }

                runs += cupRuns;
                cups[i] = new byte[capacity];
                Array.Copy(units, offset, cups[i], 0, capacity);
            }

            // One pour can merge at most one pair of runs. A solved board has one run per drink.
            if (runs - drinks > parMax)
            {
                return null;
            }

            for (var i = drinks; i < cups.Length; i++)
            {
                cups[i] = Array.Empty<byte>();
            }

            return cups;
        }
    }
}
