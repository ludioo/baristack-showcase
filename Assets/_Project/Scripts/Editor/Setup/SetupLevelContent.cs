using System.IO;
using System.Text;
using Baristack.Core.Levels;
using Baristack.Core.Puzzle;
using Baristack.Core.Solver;
using Baristack.Game.Content;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Setup
{
    /// <summary>Creates DrinkCatalog, tutorial level JSON, and LevelCatalog for CL1.3.</summary>
    public static class SetupLevelContent
    {
        private const string LevelsDir = "Assets/_Project/Content/Levels";
        private const string ContentDir = "Assets/_Project/Content";

        [MenuItem("Baristack/Setup/Create Level Content (CL1.3)")]
        public static void Create()
        {
            Directory.CreateDirectory(LevelsDir.Replace('\\', '/'));

            EnsureDrinkCatalog();
            WriteLevel(1, "tap_pour", BuildLevel1());
            WriteLevel(2, "undo", BuildLevel2());
            WriteLevel(3, "hint", BuildLevel3());
            AssetDatabase.Refresh();
            EnsureLevelCatalog();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("CL1.3 level content ready.");
        }

        private static void EnsureDrinkCatalog()
        {
            const string path = ContentDir + "/DrinkCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<DrinkCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<DrinkCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            var so = new SerializedObject(catalog);
            var drinks = so.FindProperty("_drinks");
            drinks.arraySize = 8;
            SetDrink(drinks, 0, "coffee", "Coffee", new Color(0.42f, 0.26f, 0.15f));
            SetDrink(drinks, 1, "matcha", "Matcha", new Color(0.50f, 0.70f, 0.28f));
            SetDrink(drinks, 2, "strawberry", "Strawberry Milk", new Color(0.96f, 0.56f, 0.69f));
            SetDrink(drinks, 3, "taro", "Taro", new Color(0.61f, 0.48f, 0.84f));
            SetDrink(drinks, 4, "mango", "Mango", new Color(1f, 0.65f, 0.17f));
            SetDrink(drinks, 5, "blueberry", "Blueberry", new Color(0.25f, 0.44f, 0.85f));
            SetDrink(drinks, 6, "mint", "Mint", new Color(0.31f, 0.82f, 0.71f));
            SetDrink(drinks, 7, "lemontea", "Lemon Tea", new Color(0.96f, 0.84f, 0.28f));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static void SetDrink(SerializedProperty drinks, int index, string id, string name, Color color)
        {
            var el = drinks.GetArrayElementAtIndex(index);
            el.FindPropertyRelative("id").stringValue = id;
            el.FindPropertyRelative("displayName").stringValue = name;
            el.FindPropertyRelative("color").colorValue = color;
            el.FindPropertyRelative("layerTint").colorValue = Color.Lerp(color, Color.white, 0.2f);
        }

        private static void EnsureLevelCatalog()
        {
            const string path = LevelsDir + "/LevelCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            var so = new SerializedObject(catalog);
            var levels = so.FindProperty("_levels");
            levels.arraySize = System.Math.Max(3, levels.arraySize);
            for (var i = 0; i < 3; i++)
            {
                var jsonPath = LevelsDir + "/level_" + (i + 1).ToString("000") + ".json";
                AssetDatabase.ImportAsset(jsonPath, ImportAssetOptions.ForceUpdate);
                var ta = AssetDatabase.LoadAssetAtPath<TextAsset>(jsonPath);
                if (ta == null)
                {
                    throw new System.InvalidOperationException("Missing TextAsset at " + jsonPath);
                }

                levels.GetArrayElementAtIndex(i).objectReferenceValue = ta;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
        }

        private static byte[][] BuildLevel1()
        {
            // 2 drinks would need 8 layers; tutorial uses coffee only (2 drinks = coffee+matcha)
            // coffee×4 + matcha×4, 2 empty, easy pour.
            return new[]
            {
                new byte[] { DrinkIds.Coffee, DrinkIds.Coffee, DrinkIds.Matcha, DrinkIds.Matcha },
                new byte[] { DrinkIds.Matcha, DrinkIds.Matcha, DrinkIds.Coffee, DrinkIds.Coffee },
                System.Array.Empty<byte>(),
                System.Array.Empty<byte>(),
            };
        }

        private static byte[][] BuildLevel2()
        {
            return new[]
            {
                new byte[] { DrinkIds.Coffee, DrinkIds.Matcha, DrinkIds.Taro },
                new byte[] { DrinkIds.Matcha, DrinkIds.Taro, DrinkIds.Coffee },
                new byte[] { DrinkIds.Taro, DrinkIds.Coffee, DrinkIds.Matcha },
                new byte[] { DrinkIds.Coffee, DrinkIds.Matcha, DrinkIds.Taro },
                System.Array.Empty<byte>(),
                System.Array.Empty<byte>(),
            };
        }

        private static byte[][] BuildLevel3()
        {
            return new[]
            {
                new byte[] { DrinkIds.Coffee, DrinkIds.Coffee, DrinkIds.Matcha },
                new byte[] { DrinkIds.Matcha, DrinkIds.Taro, DrinkIds.Taro },
                new byte[] { DrinkIds.Taro, DrinkIds.Taro, DrinkIds.Coffee },
                new byte[] { DrinkIds.Matcha, DrinkIds.Matcha, DrinkIds.Coffee },
                System.Array.Empty<byte>(),
                System.Array.Empty<byte>(),
            };
        }

        private static void WriteLevel(int index, string tutorial, byte[][] cups)
        {
            var boardCups = new Cup[cups.Length];
            for (var i = 0; i < cups.Length; i++)
            {
                boardCups[i] = new Cup(4, cups[i]);
            }

            var board = new Board(boardCups);
            var solve = BfsSolver.Solve(board, LevelValidator.DefaultMaxNodes);
            if (!solve.Solvable || solve.HitCap)
            {
                throw new System.InvalidOperationException("Level " + index + " not solvable optimally.");
            }

            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append("  \"schemaVersion\": 1,\n");
            sb.Append("  \"id\": \"L").Append(index.ToString("000")).Append("\",\n");
            sb.Append("  \"index\": ").Append(index).Append(",\n");
            sb.Append("  \"capacity\": 4,\n");
            sb.Append("  \"cups\": [\n");
            for (var i = 0; i < cups.Length; i++)
            {
                sb.Append("    { \"layers\": [");
                for (var L = 0; L < cups[i].Length; L++)
                {
                    if (L > 0)
                    {
                        sb.Append(", ");
                    }

                    sb.Append('"').Append(DrinkIds.GetId(cups[i][L])).Append('"');
                }

                sb.Append("] }");
                if (i < cups.Length - 1)
                {
                    sb.Append(',');
                }

                sb.Append('\n');
            }

            sb.Append("  ],\n");
            sb.Append("  \"par\": ").Append(solve.Moves.Length).Append(",\n");
            sb.Append("  \"parIsOptimal\": true,\n");
            sb.Append("  \"difficulty\": \"tutorial\",\n");
            sb.Append("  \"source\": \"handmade\",\n");
            sb.Append("  \"seed\": 0,\n");
            sb.Append("  \"tutorial\": \"").Append(tutorial).Append("\"\n");
            sb.Append("}\n");

            var path = Path.Combine(Application.dataPath, "_Project/Content/Levels/level_" + index.ToString("000") + ".json");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
            Debug.Log("Wrote " + path + " par=" + solve.Moves.Length);
        }
    }
}
