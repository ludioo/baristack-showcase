using System;
using UnityEngine;

namespace Baristack.Game.Content
{
    /// <summary>One drink entry for <see cref="DrinkCatalog"/>.</summary>
    [Serializable]
    public sealed class DrinkInfo
    {
        public string id;
        public string displayName;
        public Color color = Color.white;
        public Sprite symbol;
        public Color layerTint = Color.white;
    }
}
