using System.Collections.Generic;
using Baristack.Core.Puzzle;
using Baristack.Core.Solver;

namespace Baristack.Core.Levels
{
    /// <summary>Validates level schema, invariants, solvability, and stored par.</summary>
    public static class LevelValidator
    {
        public const int DefaultMaxNodes = 2_000_000;

        /// <summary>Validates <paramref name="level"/> using the BFS solver (cap <paramref name="maxNodes"/>).</summary>
        public static LevelValidationResult Validate(LevelDefinition level, int maxNodes = DefaultMaxNodes)
        {
            if (level == null)
            {
                return LevelValidationResult.Fail("Level is null.");
            }

            if (level.Capacity != 4)
            {
                return LevelValidationResult.Fail("Capacity must be 4.");
            }

            if (level.Cups == null || level.Cups.Length == 0)
            {
                return LevelValidationResult.Fail("Cups missing.");
            }

            if (level.Cups.Length > 12)
            {
                return LevelValidationResult.Fail("Too many cups (max 12).");
            }

            var counts = new Dictionary<byte, int>();
            var emptyCups = 0;

            for (var i = 0; i < level.Cups.Length; i++)
            {
                var layers = level.Cups[i];
                if (layers == null)
                {
                    emptyCups++;
                    continue;
                }

                if (layers.Length > level.Capacity)
                {
                    return LevelValidationResult.Fail("Cup " + i + " exceeds capacity.");
                }

                if (layers.Length == 0)
                {
                    emptyCups++;
                    continue;
                }

                for (var L = 0; L < layers.Length; L++)
                {
                    var d = layers[L];
                    if (d == DrinkIds.Empty || d > DrinkIds.LemonTea)
                    {
                        return LevelValidationResult.Fail("Cup " + i + " has an empty or unknown drink id.");
                    }

                    if (!counts.ContainsKey(d))
                    {
                        counts[d] = 0;
                    }

                    counts[d]++;
                }

                // Pre-completed: full + single drink
                if (layers.Length == level.Capacity)
                {
                    var first = layers[0];
                    var allSame = true;
                    for (var L = 1; L < layers.Length; L++)
                    {
                        if (layers[L] != first)
                        {
                            allSame = false;
                            break;
                        }
                    }

                    if (allSame)
                    {
                        return LevelValidationResult.Fail("Cup " + i + " starts already complete.");
                    }
                }
            }

            if (emptyCups < 1)
            {
                return LevelValidationResult.Fail("Need at least one empty cup.");
            }

            if (counts.Count < 2)
            {
                return LevelValidationResult.Fail("A level must contain at least two drinks.");
            }

            foreach (var kv in counts)
            {
                if (kv.Value != level.Capacity)
                {
                    return LevelValidationResult.Fail("Drink " + kv.Key + " count " + kv.Value + " != capacity.");
                }
            }

            Board board;
            try
            {
                board = LevelBoardFactory.CreateBoard(level);
            }
            catch (System.Exception ex)
            {
                return LevelValidationResult.Fail("Board build failed: " + ex.Message);
            }

            var solve = BfsSolver.Solve(board, maxNodes);
            if (solve.HitCap)
            {
                return new LevelValidationResult
                {
                    Ok = false,
                    Error = "Solver hit node cap.",
                    ComputedPar = solve.Moves != null ? solve.Moves.Length : 0,
                    HitCap = true,
                };
            }

            if (!solve.Solvable)
            {
                return LevelValidationResult.Fail("Level is not solvable.");
            }

            var par = solve.Moves.Length;
            if (level.Par != par)
            {
                return LevelValidationResult.Fail("Par mismatch: file=" + level.Par + " solver=" + par);
            }

            if (!level.ParIsOptimal)
            {
                return LevelValidationResult.Fail("Shipped levels must have parIsOptimal=true.");
            }

            return LevelValidationResult.Success(par);
        }
    }
}
