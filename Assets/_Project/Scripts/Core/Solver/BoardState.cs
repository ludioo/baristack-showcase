using System;
using System.Text;
using Baristack.Core.Puzzle;

namespace Baristack.Core.Solver
{
    /// <summary>Canonical board fingerprint (cup order independent) for solver memoization.</summary>
    public static class BoardState
    {
        /// <summary>
        /// Builds a canonical key by sorting per-cup layer signatures.
        /// Cup order on the board does not affect the key.
        /// </summary>
        public static string CanonicalKey(Board board)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            var n = board.CupCount;
            var sigs = new string[n];
            var sb = new StringBuilder(16);
            for (var i = 0; i < n; i++)
            {
                sb.Length = 0;
                var cup = board.GetCup(i);
                var count = cup.Count;
                if (count == 0)
                {
                    sigs[i] = "-";
                    continue;
                }

                for (var layer = 0; layer < count; layer++)
                {
                    if (layer > 0)
                    {
                        sb.Append(',');
                    }

                    sb.Append(cup.LayerAt(layer));
                }

                sigs[i] = sb.ToString();
            }

            Array.Sort(sigs, StringComparer.Ordinal);
            return string.Join("|", sigs);
        }

        internal static void CopyPackedCups(Board board, uint[] signatures)
        {
            for (var i = 0; i < signatures.Length; i++)
            {
                signatures[i] = board.GetCup(i).PackLayers();
            }
        }

        // A solve keeps cup count and capacity fixed, so the key only needs sorted cup layers.
        internal static string CanonicalKey(uint[] signatures, char[] key)
        {
            Array.Sort(signatures);
            for (var i = 0; i < signatures.Length; i++)
            {
                key[i * 2] = (char)signatures[i];
                key[i * 2 + 1] = (char)(signatures[i] >> 16);
            }

            return new string(key);
        }
    }
}
