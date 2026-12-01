using System;

namespace Baristack.Core.Economy
{
    /// <summary>Computes 1–3 stars from moves vs solver par.</summary>
    public static class StarRating
    {
        /// <summary>
        /// 3 if moves ≤ par; 2 if moves ≤ ceil(par × 1.5); otherwise 1.
        /// </summary>
        public static int For(int moves, int par)
        {
            if (moves < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(moves));
            }

            if (par < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(par));
            }

            if (moves <= par)
            {
                return 3;
            }

            var twoStarCap = (int)Math.Ceiling(par * 1.5);
            if (moves <= twoStarCap)
            {
                return 2;
            }

            return 1;
        }
    }
}
