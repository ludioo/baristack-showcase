using System;
using Baristack.Core.Save;

namespace Baristack.Core.Economy
{
    /// <summary>Updates the balances in the existing save without creating a second store.</summary>
    public sealed class Wallet
    {
        private readonly SaveData _profile;

        public Wallet(SaveData profile) => _profile = profile ?? throw new ArgumentNullException(nameof(profile));

        public int Coins => _profile.coins;
        public int FreeHints => _profile.freeHintsLeft;

        /// <summary>Reports whether a free use or sufficient coins are available.</summary>
        public bool CanUseHint(int cost) => cost >= 0 && (FreeHints > 0 || Coins >= cost);

        /// <summary>Consumes one successful hint, preferring the free lifetime allowance.</summary>
        public bool TryUseHint(int cost)
        {
            if (!CanUseHint(cost))
            {
                return false;
            }

            if (FreeHints > 0)
            {
                _profile.freeHintsLeft--;
            }
            else
            {
                _profile.coins -= cost;
            }

            return true;
        }

        /// <summary>Credits a nonnegative award and returns the amount added.</summary>
        public int Credit(int coins)
        {
            var credited = Math.Min(Math.Max(0, coins), int.MaxValue - Coins);
            _profile.coins += credited;
            return credited;
        }
    }
}
