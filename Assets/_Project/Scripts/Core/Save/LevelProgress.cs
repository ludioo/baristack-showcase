using System;

namespace Baristack.Core.Save
{
    /// <summary>A single level's best result.</summary>
    [Serializable]
    public sealed class LevelProgress
    {
        public int index;
        public int bestStars;
        public int bestMoves;
    }
}
