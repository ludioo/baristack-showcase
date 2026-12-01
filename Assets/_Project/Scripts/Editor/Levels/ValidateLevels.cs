using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Baristack.Core.Levels;
using Baristack.Game.Content;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Levels
{
    /// <summary>Validates every level referenced by the project catalog.</summary>
    public static class ValidateLevels
    {
        /// <summary>Logs the catalog report and fails batchmode if any row is invalid.</summary>
        [MenuItem("Baristack/Levels/Validate All")]
        public static void Run()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LevelAssetFiles.CatalogPath);
            var ok = Report(catalog != null ? catalog.Levels : null, out var report);
            if (ok)
            {
                Debug.Log(report);
                return;
            }

            Debug.LogError(report);
            if (Application.isBatchMode)
            {
                throw new InvalidOperationException("Catalog validation failed.");
            }
        }

        internal static bool Report(IReadOnlyList<TextAsset> levels, out string report)
        {
            if (levels == null || levels.Count == 0)
            {
                report = "Level catalog is missing or empty.";
                return false;
            }

            var table = new StringBuilder("Index | File | Stored par | Solver par | Result\n");
            var passing = 0;
            for (var i = 0; i < levels.Count; i++)
            {
                var text = levels[i];
                var fileName = text != null ? text.name : "(missing)";
                var storedPar = "-";
                var computedPar = "-";
                string status;
                try
                {
                    var level = LevelLoader.Load(text);
                    storedPar = level.Par.ToString();
                    var name = Path.GetFileNameWithoutExtension(LevelAssetFiles.GetPath(i + 1));
                    if (fileName != name || level.Index != i + 1 || level.Id != "L" + name.Substring(6))
                    {
                        throw new InvalidOperationException("Catalog position, filename, id and index must match.");
                    }

                    var validation = LevelValidator.Validate(level);
                    if (validation.ComputedPar > 0)
                    {
                        computedPar = validation.ComputedPar.ToString();
                    }

                    status = validation.Ok ? "PASS" : "FAIL: " + validation.Error;
                    if (validation.Ok)
                    {
                        passing++;
                    }
                }
                catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
                {
                    status = "FAIL: " + exception.Message;
                }

                table.AppendLine($"{i + 1} | {fileName} | {storedPar} | {computedPar} | {status}");
            }

            table.Append($"{passing}/{levels.Count} levels valid.");
            report = table.ToString();
            return passing == levels.Count;
        }
    }
}
