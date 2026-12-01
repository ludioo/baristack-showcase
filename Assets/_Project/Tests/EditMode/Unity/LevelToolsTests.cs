using Baristack.Core.Levels;
using Baristack.Editor.Levels;
using Baristack.Game.Content;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Baristack.Tests.EditMode.Unity
{
    public sealed class LevelToolsTests
    {
        [Test]
        public void SameSeedAndIndex_CreateIdenticalJson()
        {
            var first = LevelGenerator.Generate(3, 2, 4, 123, 5, 9, 30);
            var second = LevelGenerator.Generate(3, 2, 4, 123, 5, 9, 30);
            var json = LevelAssetFiles.ToJson(first, 4, "easy");

            Assert.That(LevelAssetFiles.ToJson(second, 4, "easy"), Is.EqualTo(json));
            var reopened = LevelLoader.LoadFromJson(json);
            Assert.That(reopened.Id, Is.EqualTo("L004"));
            Assert.That(reopened.Seed, Is.EqualTo(123));
            Assert.That(reopened.Source, Is.EqualTo("generator-v1"));
            Assert.That(reopened.Par, Is.EqualTo(first.Par));
            Assert.That(LevelValidator.Validate(reopened).Ok, Is.True);
        }

        [Test]
        public void CatalogReport_RejectsBrokenJsonAndContinues()
        {
            var broken = new TextAsset("{ invalid json") { name = "level_001" };
            try
            {
                var valid = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelAssetFiles.GetPath(2));
                Assert.That(ValidateLevels.Report(new[] { broken, valid }, out var report), Is.False);
                Assert.That(report, Does.Contain("1 | level_001 | - | - | FAIL:"));
                Assert.That(report, Does.Contain("2 | level_002 | 9 | 9 | PASS"));
                Assert.That(report, Does.Contain("1/2 levels valid"));
            }
            finally
            {
                Object.DestroyImmediate(broken);
            }
        }
    }
}
