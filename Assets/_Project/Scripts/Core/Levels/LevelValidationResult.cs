namespace Baristack.Core.Levels
{
    /// <summary>Outcome of <see cref="LevelValidator.Validate"/>.</summary>
    public sealed class LevelValidationResult
    {
        /// <summary>True when all checks passed.</summary>
        public bool Ok { get; set; }

        /// <summary>Human-readable failure reason when not ok.</summary>
        public string Error { get; set; }

        /// <summary>Solver par when validation ran the solver.</summary>
        public int ComputedPar { get; set; }

        /// <summary>True when the solver hit its node cap.</summary>
        public bool HitCap { get; set; }

        public static LevelValidationResult Success(int par)
        {
            return new LevelValidationResult { Ok = true, Error = null, ComputedPar = par, HitCap = false };
        }

        public static LevelValidationResult Fail(string error)
        {
            return new LevelValidationResult { Ok = false, Error = error };
        }
    }
}
