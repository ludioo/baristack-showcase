using System;
using System.Collections.Generic;
using Baristack.Core.Levels;
using UnityEngine;

namespace Baristack.Game.Content
{
    /// <summary>Ordered list of level JSON TextAssets.</summary>
    [CreateAssetMenu(menuName = "Baristack/Level Catalog", fileName = "LevelCatalog")]
    public sealed class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<TextAsset> _levels = new List<TextAsset>();

        /// <summary>Levels in play order (index 0 = level 1).</summary>
        public IReadOnlyList<TextAsset> Levels => _levels;

        /// <summary>Count of registered levels.</summary>
        public int Count => _levels != null ? _levels.Count : 0;

        /// <summary>TextAsset at 0-based catalog index.</summary>
        public TextAsset Get(int index)
        {
            return _levels[index];
        }
        /// <summary>Reads a level safely for the menu and normal gameplay navigation.</summary>
        public bool TryLoad(int index, out LevelDefinition level)
        {
            level = null;
            if (index < 1 || index > Count)
            {
                return false;
            }

            try
            {
                var candidate = LevelLoader.Load(Get(index - 1));
                if (candidate.Index != index || candidate.Capacity != 4 ||
                    candidate.Cups.Length < 2 || candidate.Cups.Length > 12)
                {
                    throw new InvalidOperationException("Level metadata or board size is invalid.");
                }

                LevelBoardFactory.CreateBoard(candidate);
                level = candidate;
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is InvalidOperationException)
            {
                Debug.LogWarning($"[Baristack] Level {index}: {exception.Message}");
                return false;
            }
        }
    }
}
