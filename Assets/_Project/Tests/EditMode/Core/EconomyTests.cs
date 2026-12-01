using Baristack.Core.Config;
using Baristack.Core.Economy;
using Baristack.Core.Save;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Core
{
    public sealed class EconomyTests
    {
        [TestCase(1, 15)]
        [TestCase(2, 20)]
        [TestCase(3, 25)]
        public void WinReward_UsesStars(int stars, int reward)
        {
            Assert.That(EconomyRules.WinReward(stars, GameConfig.Defaults), Is.EqualTo(reward));
        }

        [TestCase(100, 3)]
        [TestCase(72, 1)]
        public void CreateNew_UsesConfiguredDefaults(int coins, int freeHints)
        {
            var profile = SaveData.CreateNew(new GameConfig(startingCoins: coins, freeHints: freeHints));
            Assert.That(profile.coins, Is.EqualTo(coins));
            Assert.That(profile.freeHintsLeft, Is.EqualTo(freeHints));
        }

        [TestCase(0, 1, true, 0, 0)]
        [TestCase(30, 0, true, 0, 0)]
        [TestCase(29, 0, false, 29, 0)]
        public void UseHint_PrefersFreeHintAndRespectsPrice(int coins, int freeHints, bool succeeds,
            int expectedBalance, int expectedFreeHints)
        {
            var profile = SaveData.CreateNew(new GameConfig(startingCoins: coins, freeHints: freeHints));
            var wallet = new Wallet(profile);

            Assert.That(wallet.TryUseHint(GameConfig.Defaults.HintCost), Is.EqualTo(succeeds));
            Assert.That(wallet.Coins, Is.EqualTo(expectedBalance));
            Assert.That(wallet.FreeHints, Is.EqualTo(expectedFreeHints));
        }

        [TestCase(3, 3, false, false)]
        [TestCase(4, 2, false, false)]
        [TestCase(4, 3, false, true)]
        [TestCase(4, 4, false, true)]
        [TestCase(7, 3, true, false)]
        public void InterstitialRequiresEligibleLevelAndInterval(int level, int completions, bool owned, bool eligible)
        {
            Assert.That(AdPacing.ShouldShowInterstitial(level, completions, GameConfig.Defaults, owned),
                Is.EqualTo(eligible));
        }
    }
}
