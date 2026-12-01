using System;
using System.Globalization;
using System.IO;
using System.Text;
using Baristack.Core.Levels;
using Baristack.Game.Content;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Levels
{
    internal static class LevelAssetFiles
    {
        internal const string Folder = "Assets/_Project/Content/Levels";
        internal const string CatalogPath = Folder + "/LevelCatalog.asset";

        internal static string GetPath(int index)
        {
            return Folder + "/level_" + index.ToString("000", CultureInfo.InvariantCulture) + ".json";
        }

        internal static string ToJson(LevelDefinition level, int index, string difficulty)
        {
            if (index < 1 || index > 30)
            {
                throw new ArgumentOutOfRangeException(nameof(index), "Use a level number between 1 and 30.");
            }

            var dto = new LevelFileDto
            {
                schemaVersion = 1,
                id = "L" + index.ToString("000", CultureInfo.InvariantCulture),
                index = index,
                capacity = level.Capacity,
                cups = new CupDto[level.Cups.Length],
                par = level.Par,
                parIsOptimal = level.ParIsOptimal,
                difficulty = difficulty,
                source = level.Source,
                seed = level.Seed,
                tutorial = level.Tutorial,
            };
            for (var i = 0; i < level.Cups.Length; i++)
            {
                var layers = Array.ConvertAll(level.Cups[i], DrinkIds.GetId);
                dto.cups[i] = new CupDto { layers = layers };
            }

            return JsonUtility.ToJson(dto, true).Replace("\r\n", "\n") + "\n";
        }

        internal static void Write(int index, string json)
        {
            File.WriteAllText(GetPath(index), json, new UTF8Encoding(false));
            AssetDatabase.ImportAsset(GetPath(index));
        }
    }
}
