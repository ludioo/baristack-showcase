using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Baristack.Services.Analytics;
using NUnit.Framework;

namespace Baristack.Tests.EditMode.Unity
{
    public sealed class AnalyticsContractTests
    {
        [TestCase(typeof(AnalyticsEvents), 13)]
        [TestCase(typeof(AnalyticsKeys), 17)]
        public void NamesFitFirebaseLimits(System.Type contract, int count)
        {
            var names = contract.GetFields(BindingFlags.Public | BindingFlags.Static)
                .Where(field => field.IsLiteral).Select(field => (string)field.GetRawConstantValue()).ToArray();
            Assert.That(names.Length, Is.EqualTo(count));
            Assert.That(names.Distinct().Count(), Is.EqualTo(count));
            foreach (var name in names)
            {
                Assert.That(Regex.IsMatch(name, @"^(?!(firebase|google|ga)_)[A-Za-z][A-Za-z0-9_]{0,39}$"), Is.True, name);
            }
        }

        [Test]
        public void DebugHistoryDiscardsTheOldestOfTwenty()
        {
            var history = new DebugAnalyticsService();
            for (var i = 0; i < 24; i++)
            {
                history.LogEvent(AnalyticsEvents.LevelStart, new AnalyticsParam(AnalyticsKeys.LevelIndex, i));
            }

            var retained = history.Snapshot();
            Assert.That(retained.Length, Is.EqualTo(20));
            Assert.That(retained[0].Parameters[0].Integer, Is.EqualTo(4));
            Assert.That(retained[19].Parameters[0].Integer, Is.EqualTo(23));
        }
    }
}
