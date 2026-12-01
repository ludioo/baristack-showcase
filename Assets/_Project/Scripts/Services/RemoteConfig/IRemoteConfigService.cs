using System;
using Baristack.Core.Config;

namespace Baristack.Services.RemoteConfig
{
    /// <summary>Provides typed config values immediately and can activate refreshed values.</summary>
    public interface IRemoteConfigService
    {
        /// <summary>Gets the active configuration, initialized to local values.</summary>
        GameConfig Current { get; }

        /// <summary>Identifies the active source for development diagnostics.</summary>
        string Source { get; }

        /// <summary>Completes once the provider finishes activating available values.</summary>
        void FetchAndActivate(Action onDone);
    }
}
