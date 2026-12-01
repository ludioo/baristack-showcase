using System;
using Baristack.Core.Config;

namespace Baristack.Services.RemoteConfig
{
    /// <summary>Uses bundled game settings independently of network or platform.</summary>
    public sealed class LocalRemoteConfigService : IRemoteConfigService
    {
        public LocalRemoteConfigService(GameConfig config) => Current = config ?? GameConfig.Defaults;

        /// <inheritdoc/>
        public GameConfig Current { get; }

        /// <inheritdoc/>
        public string Source => "defaults";

        /// <inheritdoc/>
        public void FetchAndActivate(Action onDone) => onDone?.Invoke();
    }
}
