using System;

namespace Baristack.Core.Save
{
    /// <summary>Preferences kept with the player's local save.</summary>
    [Serializable]
    public sealed class SaveSettings
    {
        public bool sfx;
        public bool music;
        public bool haptics;
        public bool drinkSymbols;
        public bool reduceMotion;
    }
}
