using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Baristack.Core.Levels;
using Baristack.Core.Solver;
using Baristack.Game.Content;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Baristack.Editor.Levels
{
    /// <summary>Generates the shipped level pack using a fixed seed sequence.</summary>
    public static class BatchGenerate
    {
        private const int TrialsPerLevel = 100;

        /// <summary>Creates L004–L030, publishes their references, and writes the catalog report.</summary>
        public static void Run()
        {
            var timer = Stopwatch.StartNew();
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelAssetFiles.CatalogPath);
            if (catalog == null)
            {
                throw new InvalidOperationException("Create the tutorial catalog before generating levels.");
            }

            var levels = new LevelDefinition[LevelRamp.LevelCount];
            var json = new string[levels.Length];
            var keys = new HashSet<string>(StringComparer.Ordinal);
            for (var index = 1; index <= levels.Length; index++)
            {
                if (index <= 3)
                {
                    var tutorial = LoadAsset(index);
                    var validation = LevelValidator.Validate(tutorial);
                    if (tutorial.Index != index || tutorial.Source != "handmade" || !validation.Ok ||
                        !keys.Add(BoardState.CanonicalKey(LevelBoardFactory.CreateBoard(tutorial))))
                    {
                        throw new InvalidOperationException($"Tutorial L{index:000} is invalid: {validation.Error}");
                    }

                    levels[index - 1] = tutorial;
                    continue;
                }

                var level = GenerateNext(index, levels[index - 2], keys);
                json[index - 1] = LevelAssetFiles.ToJson(level, index, level.Difficulty);
                var reopened = LevelLoader.LoadFromJson(json[index - 1]);
                var result = LevelValidator.Validate(reopened);
                if (!result.Ok)
                {
                    throw new InvalidOperationException($"Generated L{index:000} failed validation: {result.Error}");
                }

                levels[index - 1] = reopened;
            }

            var generationSeconds = timer.Elapsed.TotalSeconds;
            AssetDatabase.StartAssetEditing();
            try
            {
                for (var index = 4; index <= levels.Length; index++)
                {
                    LevelAssetFiles.Write(index, json[index - 1]);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            var serialized = new SerializedObject(catalog);
            var entries = serialized.FindProperty("_levels");
            entries.arraySize = levels.Length;
            for (var index = 1; index <= levels.Length; index++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(LevelAssetFiles.GetPath(index));
                if (asset == null)
                {
                    throw new InvalidOperationException($"Could not import level L{index:000}.");
                }

                entries.GetArrayElementAtIndex(index - 1).objectReferenceValue = asset;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            WriteReport(levels);
            Debug.Log($"Generation and validation: {generationSeconds:F3} s. Total batch: {timer.Elapsed.TotalSeconds:F3} s.");
            ValidateLevels.Run();
        }

        private static LevelDefinition GenerateNext(int index, LevelDefinition previous, HashSet<string> keys)
        {
            var band = LevelRamp.For(index);
            var previousDrinks = CountDrinks(previous);
            var startSeed = LevelRamp.BaseSeed + index * 1000;
            for (var retry = 0; retry < TrialsPerLevel; retry++)
            {
                var seed = startSeed + retry;
                LevelDefinition candidate;
                try
                {
                    candidate = LevelGenerator.Generate(
                        band.Drinks, LevelRamp.EmptyCups, 4, seed, band.ParMin, band.ParMax, 1);
                }
                catch (InvalidOperationException exception)
                {
                    Debug.Log($"L{index:000} skipped. {exception.Message}");
                    continue;
                }

                var key = BoardState.CanonicalKey(LevelBoardFactory.CreateBoard(candidate));
                if ((previousDrinks == band.Drinks && candidate.Par == previous.Par) || !keys.Add(key))
                {
                    Debug.Log($"L{index:000} skipped seed {seed}, par {candidate.Par}. Duplicate layout or adjacent par.");
                    continue;
                }

                candidate.Difficulty = band.Difficulty;
                Debug.Log($"L{index:000} accepted seed {seed}, par {candidate.Par}.");
                return candidate;
            }

            throw new InvalidOperationException(
                $"L{index:000} exhausted {TrialsPerLevel} seeds from {startSeed}. The catalog was not changed.");
        }

        private static LevelDefinition LoadAsset(int index)
        {
            return LevelLoader.Load(AssetDatabase.LoadAssetAtPath<TextAsset>(LevelAssetFiles.GetPath(index)));
        }

        private static int CountDrinks(LevelDefinition level)
        {
            var drinks = new HashSet<byte>();
            foreach (var cup in level.Cups)
            {
                drinks.UnionWith(cup);
            }

            return drinks.Count;
        }

        private static void WriteReport(LevelDefinition[] levels)
        {
            var report = new StringBuilder();
            report.Append("# Baristack levels\n\n");
            report.Append("L001–L003 are handmade. L002 has solver par 9, above the tutorial target of 2–6. ");
            report.Append("A BC2 flag for a tutorial is addressed by hand and revalidated (D35).\n\n");
            report.Append("Generated levels use two empty cups. L009–L011 are easy and L012–L014 are medium. ");
            report.Append("L021–L023 are medium and L024–L026 are hard. The par bands follow data-model §2. ");
            report.Append("The fixed base seed is ").Append(LevelRamp.BaseSeed).Append(". A trial adds the level index × 1000 and its retry number.\n\n");
            report.Append("| Index | Difficulty | Drinks | Cups | Par | Seed |\n");
            report.Append("|---:|---|---:|---:|---:|---:|\n");
            foreach (var level in levels)
            {
                report.AppendFormat(CultureInfo.InvariantCulture, "| {0} | {1} | {2} | {3} | {4} | {5} |\n",
                    level.Index, level.Difficulty, CountDrinks(level), level.Cups.Length, level.Par, level.Seed);
            }

            File.WriteAllText("docs/levels.md", report.ToString(), new UTF8Encoding(false));
        }
    }
}
