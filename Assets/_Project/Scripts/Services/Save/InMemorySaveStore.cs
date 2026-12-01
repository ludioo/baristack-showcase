using System;
using Baristack.Core.Config;
using Baristack.Core.Save;
using UnityEngine;

namespace Baristack.Services.Save
{
    /// <summary>Keeps serialized snapshots for tests and direct Main scene preview.</summary>
    public sealed class InMemorySaveStore : ISaveStore
    {
        private string _snapshot;

        /// <inheritdoc/>
        public bool RecoveredOnLoad => false;

        /// <inheritdoc/>
        public SaveData Load(GameConfig initialConfig = null)
        {
            return _snapshot == null ? SaveData.CreateNew(initialConfig) : JsonUtility.FromJson<SaveData>(_snapshot);
        }

        /// <inheritdoc/>
        public void Save(SaveData data)
        {
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            _snapshot = JsonUtility.ToJson(data);
        }
    }
}
