using System;
using Baristack.Core.Config;
using Baristack.Core.Save;
using UnityEngine;

namespace Baristack.Services.Save
{
    /// <summary>Stores the versioned save as one PlayerPrefs payload.</summary>
    public sealed class PlayerPrefsSaveStore : ISaveStore
    {
        /// <summary>Key for the schema-v1 player profile.</summary>
        public const string Key = "baristack.save.v1";

        /// <inheritdoc/>
        public bool RecoveredOnLoad { get; private set; }

        /// <inheritdoc/>
        public SaveData Load(GameConfig initialConfig = null)
        {
            RecoveredOnLoad = false;
            if (!PlayerPrefs.HasKey(Key))
            {
                return SaveData.CreateNew(initialConfig);
            }

            var json = PlayerPrefs.GetString(Key);
            SaveData saved = null;
            if (!string.IsNullOrWhiteSpace(json))
            {
                try
                {
                    saved = JsonUtility.FromJson<SaveData>(json);
                }
                catch (ArgumentException)
                {
                    // Invalid JSON and unsupported payloads use the same recovery path.
                }
            }

            var result = SaveMigration.Recover(saved, out var recovered, initialConfig);
            RecoveredOnLoad = recovered;
            if (recovered)
            {
                Debug.LogWarning("[Baristack] Invalid save data. Created a new profile.");
                Save(result);
            }

            return result;
        }

        /// <inheritdoc/>
        public void Save(SaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
