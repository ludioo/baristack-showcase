using System;
using System.IO;
using System.Linq;
using Baristack.Core.Levels;
using Baristack.Game.Content;
using UnityEditor;
using UnityEngine;

namespace Baristack.Editor.Levels
{
    internal sealed class LevelGeneratorWindow : EditorWindow
    {
        private static readonly string[] Difficulties = { "easy", "medium", "hard" };

        private int _drinks = 3;
        private int _emptyCups = 2;
        private int _capacity = 4;
        private int _seed = 40031;
        private int _count = 1;
        private int _parMin = 5;
        private int _parMax = 9;
        private int _maxAttempts = 50;
        private int _index = 4;
        private int _difficulty;
        private int _selected;
        private LevelDefinition[] _candidates = Array.Empty<LevelDefinition>();
        private string[] _candidateLabels = Array.Empty<string>();
        private string _status;
        private MessageType _messageType;
        private Vector2 _scroll;

        [MenuItem("Baristack/Levels/Generator")]
        private static void Open()
        {
            var window = GetWindow<LevelGeneratorWindow>("Level Generator");
            window.minSize = new Vector2(490, 430);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            DrawOptions();
            if (GUILayout.Button("Preview"))
            {
                GeneratePreview();
            }

            if (!string.IsNullOrEmpty(_status))
            {
                EditorGUILayout.HelpBox(_status, _messageType);
            }

            if (_candidates.Length > 0)
            {
                _selected = EditorGUILayout.Popup("Candidate", _selected, _candidateLabels);
                DrawBoard(_candidates[_selected]);
            }

            EditorGUILayout.Space();
            _index = EditorGUILayout.IntField("Level number", _index);
            _difficulty = EditorGUILayout.Popup("Difficulty", _difficulty, Difficulties);
            using (new EditorGUI.DisabledScope(_candidates.Length == 0 || _index < 1 || _index > 30))
            {
                if (GUILayout.Button("Save"))
                {
                    SaveLevel();
                }
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawOptions()
        {
            EditorGUILayout.LabelField("Generate a level", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            _drinks = EditorGUILayout.IntField("Drinks", _drinks);
            _emptyCups = EditorGUILayout.IntField("Empty cups", _emptyCups);
            _capacity = EditorGUILayout.IntField("Cup capacity", _capacity);
            _seed = EditorGUILayout.IntField("Seed", _seed);
            _count = EditorGUILayout.IntField("Candidate count", _count);
            _parMin = EditorGUILayout.IntField("Minimum par", _parMin);
            _parMax = EditorGUILayout.IntField("Maximum par", _parMax);
            _maxAttempts = EditorGUILayout.IntField("Attempts per candidate", _maxAttempts);
            if (EditorGUI.EndChangeCheck())
            {
                _candidates = Array.Empty<LevelDefinition>();
                _status = null;
            }
        }

        private void GeneratePreview()
        {
            _candidates = Array.Empty<LevelDefinition>();
            _status = null;
            if (_count < 1 || _count > 10)
            {
                SetStatus("Use between 1 and 10 preview candidates.", MessageType.Error);
                return;
            }

            var candidates = new LevelDefinition[_count];
            try
            {
                for (var i = 0; i < candidates.Length; i++)
                {
                    candidates[i] = LevelGenerator.Generate(
                        _drinks, _emptyCups, _capacity, unchecked(_seed + i), _parMin, _parMax, _maxAttempts);
                }
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
            {
                SetStatus(exception.Message, MessageType.Error);
                return;
            }

            _selected = 0;
            _candidates = candidates;
            _candidateLabels = candidates.Select(candidate => $"Seed {candidate.Seed} · Par {candidate.Par}").ToArray();
        }

        private static void DrawBoard(LevelDefinition level)
        {
            var catalog = AssetDatabase.LoadAssetAtPath<DrinkCatalog>("Assets/_Project/Content/DrinkCatalog.asset");
            EditorGUILayout.LabelField("Cup layers, bottom to top", EditorStyles.boldLabel);
            for (var i = 0; i < level.Cups.Length; i++)
            {
                var layers = level.Cups[i];
                var slots = new string[level.Capacity];
                for (var layer = 0; layer < slots.Length; layer++)
                {
                    slots[layer] = layer >= layers.Length
                        ? "Empty"
                        : catalog?.FindByByteId(layers[layer])?.displayName ?? DrinkIds.GetId(layers[layer]);
                }

                EditorGUILayout.LabelField($"Cup {i + 1}", string.Join("  |  ", slots));
            }
        }

        private void SaveLevel()
        {
            var path = LevelAssetFiles.GetPath(_index);
            if (File.Exists(path) && !EditorUtility.DisplayDialog(
                "Replace level file?", $"Replace {path}?", "Replace", "Cancel"))
            {
                return;
            }

            try
            {
                LevelAssetFiles.Write(_index, LevelAssetFiles.ToJson(_candidates[_selected], _index, Difficulties[_difficulty]));
                SetStatus($"Saved {path}", MessageType.Info);
            }
            catch (IOException exception)
            {
                SetStatus(exception.Message, MessageType.Error);
            }
            catch (UnauthorizedAccessException exception)
            {
                SetStatus(exception.Message, MessageType.Error);
            }
        }

        private void SetStatus(string message, MessageType type)
        {
            _status = message;
            _messageType = type;
        }
    }
}
