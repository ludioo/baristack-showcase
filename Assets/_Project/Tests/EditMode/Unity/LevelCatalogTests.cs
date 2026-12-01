using System.Globalization;
using Baristack.Core.Levels;
using Baristack.Game.Content;
using Baristack.Tests.EditMode.Core;
using NUnit.Framework;
using UnityEditor;

namespace Baristack.Tests.EditMode.Unity
{
    public sealed class LevelCatalogTests
    {
        [Test]
        public void LevelCatalog_ContainsThirtyValidatedLevelsInOrder()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(
                "Assets/_Project/Content/Levels/LevelCatalog.asset");
            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Count, Is.EqualTo(LevelRamp.LevelCount));

            var drinks = AssetDatabase.LoadAssetAtPath<DrinkCatalog>("Assets/_Project/Content/DrinkCatalog.asset");
            Assert.That(drinks, Is.Not.Null);
            Assert.That(drinks.Drinks.Length, Is.EqualTo(8));

            var rules = new LevelPackAssertions();
            for (var i = 0; i < catalog.Count; i++)
            {
                var asset = catalog.Get(i);
                Assert.That(asset, Is.Not.Null, "Level " + (i + 1));
                Assert.That(asset.name, Is.EqualTo("level_" + (i + 1).ToString("000", CultureInfo.InvariantCulture)));
                rules.Verify(LevelLoader.Load(asset), i + 1);
            }
        }
    }
}
