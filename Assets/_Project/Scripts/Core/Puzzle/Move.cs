namespace Baristack.Core.Puzzle
{
    /// <summary>A pour of <see cref="Amount"/> layers of <see cref="Drink"/> from one cup to another.</summary>
    public readonly struct Move
    {
        /// <summary>Source cup index.</summary>
        public int From { get; }

        /// <summary>Target cup index.</summary>
        public int To { get; }

        /// <summary>How many contiguous top layers move.</summary>
        public int Amount { get; }

        /// <summary>Drink id (1..n); 0 is empty and unused for valid moves.</summary>
        public byte Drink { get; }

        /// <summary>Creates a move descriptor.</summary>
        public Move(int from, int to, int amount, byte drink)
        {
            From = from;
            To = to;
            Amount = amount;
            Drink = drink;
        }
    }
}
