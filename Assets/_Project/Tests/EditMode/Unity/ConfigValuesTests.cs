using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Baristack.Core.Config;
using Baristack.Services.RemoteConfig;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Unity
{
    public sealed class ConfigValuesTests
    {
        [Test]
        public void TypedOverridesPreserveFallbackForInvalidValues()
        {
            var values = new Dictionary<string, string>
            {
                [ConfigKeys.HintCost] = "20",
                [ConfigKeys.Label] = "rc-test-1",
                [ConfigKeys.StartingCoins] = "-1",
                [ConfigKeys.HintNodeCap] = "no",
                [ConfigKeys.InterstitialEveryNLevels] = "0",
                [ConfigKeys.InterstitialMinLevel] = "3",
                [ConfigKeys.ExtraCupEnabled] = "false",
            };
            var merged = ConfigValues.Merge(GameConfig.Defaults,
                key => values.TryGetValue(key, out var value) ? value : null, out var usedRemote);
            Assert.That(usedRemote, Is.True);

            Assert.That(ConfigValues.Defaults(GameConfig.Defaults), Has.Count.EqualTo(11));
            Assert.That(merged.HintCost, Is.EqualTo(20));
            Assert.That(merged.Label, Is.EqualTo("rc-test-1"));
            Assert.That(merged.StartingCoins, Is.EqualTo(100));
            Assert.That(merged.HintNodeCap, Is.EqualTo(GameConfig.DefaultHintNodeCap));
            Assert.That(merged.InterstitialEveryNLevels, Is.EqualTo(3));
            Assert.That(merged.InterstitialMinLevel, Is.EqualTo(4));
            Assert.That(merged.ExtraCupEnabled, Is.False);
        }

        [Test]
        public void InvalidOverridesDoNotClaimRemoteSource()
        {
            var rejected = ConfigValues.Merge(GameConfig.Defaults,
                key => key == ConfigKeys.HintCost ? "-1" : null, out var usedRemote);
            Assert.That(rejected.HintCost, Is.EqualTo(30));
            Assert.That(usedRemote, Is.False);
        }

        [Test]
        public async Task ExpiredOrFailedFetchDoesNotActivate()
        {
            var pending = new TaskCompletionSource<bool>();
            Assert.That(await ConfigValues.ReadyBefore(pending.Task, TimeSpan.FromMilliseconds(5)), Is.False);
            pending.SetResult(true);
            Assert.That(await ConfigValues.ReadyBefore(Task.FromResult(false), TimeSpan.FromSeconds(1)), Is.False);
            Assert.That(await ConfigValues.ReadyBefore(Task.FromResult(true), TimeSpan.FromSeconds(1)), Is.True);
        }
    }
}
