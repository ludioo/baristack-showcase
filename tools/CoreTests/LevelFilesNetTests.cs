using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Baristack.Core.Levels;
using Baristack.Tests.EditMode.Core;
using NUnit.Framework;

namespace Baristack.Tests.CoreTests
{
    /// <summary>.NET-only level JSON validation via System.Text.Json (not compiled by Unity).</summary>
    public sealed class LevelFilesNetTests
    {
        [Test]
        public void ShippedFiles_ContainThirtyValidatedLevelsInOrder()
        {
            var dir = FindLevelsDir();
            Assert.That(Directory.Exists(dir), Is.True, "Levels dir missing: " + dir);

            Assert.That(Directory.GetFiles(dir, "level_*.json").Length, Is.EqualTo(LevelRamp.LevelCount));
            var rules = new LevelPackAssertions();
            for (var i = 1; i <= LevelRamp.LevelCount; i++)
            {
                var path = Path.Combine(dir, "level_" + i.ToString("000") + ".json");
                Assert.That(File.Exists(path), Is.True, "Missing " + path);
                var level = Parse(File.ReadAllText(path));
                rules.Verify(level, i);
            }
        }

        private static string FindLevelsDir()
        {
            var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
            while (dir != null)
            {
                var probe = Path.Combine(dir.FullName, "Assets", "_Project", "Content", "Levels");
                if (Directory.Exists(probe))
                {
                    return probe;
                }

                dir = dir.Parent;
            }

            return Path.Combine("Assets", "_Project", "Content", "Levels");
        }

        private static LevelDefinition Parse(string json)
        {
            using (var doc = JsonDocument.Parse(json))
            {
                var root = doc.RootElement;
                Assert.That(root.GetProperty("schemaVersion").GetInt32(), Is.EqualTo(1));
                var cupsEl = root.GetProperty("cups");
                var cups = new byte[cupsEl.GetArrayLength()][];
                var ci = 0;
                foreach (var cup in cupsEl.EnumerateArray())
                {
                    var layersEl = cup.GetProperty("layers");
                    var list = new List<byte>();
                    foreach (var layer in layersEl.EnumerateArray())
                    {
                        var id = DrinkIds.FromString(layer.GetString());
                        if (id == DrinkIds.Empty)
                        {
                            throw new InvalidOperationException("Unknown drink in JSON.");
                        }

                        list.Add(id);
                    }

                    cups[ci++] = list.ToArray();
                }

                return new LevelDefinition
                {
                    Id = root.GetProperty("id").GetString(),
                    Index = root.GetProperty("index").GetInt32(),
                    Capacity = root.GetProperty("capacity").GetInt32(),
                    Cups = cups,
                    Par = root.GetProperty("par").GetInt32(),
                    ParIsOptimal = root.GetProperty("parIsOptimal").GetBoolean(),
                    Difficulty = root.GetProperty("difficulty").GetString(),
                    Source = root.GetProperty("source").GetString(),
                    Seed = root.GetProperty("seed").GetInt32(),
                    Tutorial = root.TryGetProperty("tutorial", out var t) ? t.GetString() : string.Empty,
                };
            }
        }
    }
}
