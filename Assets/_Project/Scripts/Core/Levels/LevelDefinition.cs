namespace Baristack.Core.Levels
{
    /// <summary>Engine-free level description loaded from JSON / catalogs.</summary>
    public sealed class LevelDefinition
    {
        /// <summary>Level id (e.g. L001).</summary>
        public string Id { get; set; }

        /// <summary>1-based index.</summary>
        public int Index { get; set; }

        /// <summary>Cup capacity (v1 = 4).</summary>
        public int Capacity { get; set; }

        /// <summary>Cups as bottom→top drink bytes (0 unused; arrays are dense filled layers only).</summary>
        public byte[][] Cups { get; set; }

        /// <summary>Solver shortest path length.</summary>
        public int Par { get; set; }

        /// <summary>True when par is proven optimal (solver did not hit cap).</summary>
        public bool ParIsOptimal { get; set; }

        /// <summary>tutorial / easy / medium / hard.</summary>
        public string Difficulty { get; set; }

        /// <summary>handmade / generator-v1.</summary>
        public string Source { get; set; }

        /// <summary>Generator seed (0 for handmade).</summary>
        public int Seed { get; set; }

        /// <summary>Tutorial tag or empty.</summary>
        public string Tutorial { get; set; }
    }
}
