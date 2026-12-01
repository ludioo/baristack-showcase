using Baristack.Core.Config;
using Baristack.Core.Save;

namespace Baristack.Services.Save
{
    /// <summary>Loads and writes a profile independently of the game UI.</summary>
    public interface ISaveStore
    {
        /// <summary>True when the most recent load recovered invalid stored data.</summary>
        bool RecoveredOnLoad { get; }

        /// <summary>Loads an existing profile or creates a first-launch state.</summary>
        SaveData Load(GameConfig initialConfig = null);

        /// <summary>Writes a snapshot of the current profile.</summary>
        void Save(SaveData data);
    }
}
