using System;
using UnityEngine;

namespace Baristack.Game.Content
{
    /// <summary>JsonUtility DTO for level_NNN.json (cups as objects, not nested arrays).</summary>
    [Serializable]
    public sealed class LevelFileDto
    {
        public int schemaVersion;
        public string id;
        public int index;
        public int capacity;
        public CupDto[] cups;
        public int par;
        public bool parIsOptimal;
        public string difficulty;
        public string source;
        public int seed;
        public string tutorial;
    }

    /// <summary>One cup's layers bottom→top as drink id strings.</summary>
    [Serializable]
    public sealed class CupDto
    {
        public string[] layers;
    }
}
