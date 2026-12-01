#if UNITY_ANDROID && !UNITY_EDITOR && BARISTACK_FIREBASE
using System;
using System.Threading.Tasks;
using Baristack.Core.Config;
using Firebase.RemoteConfig;
using UnityEngine;

namespace Baristack.Services.RemoteConfig
{
    /// <summary>Activates a valid remote snapshot without delaying the game.</summary>
    public sealed class FirebaseRemoteConfigService : IRemoteConfigService
    {
        private readonly Action _enableAnalytics;
        private bool _started;

        public FirebaseRemoteConfigService(GameConfig defaults, Action enableAnalytics)
        {
            Current = defaults;
            _enableAnalytics = enableAnalytics;
        }

        /// <inheritdoc/>
        public GameConfig Current { get; private set; }
        /// <inheritdoc/>
        public string Source { get; private set; } = "defaults";

        /// <inheritdoc/>
        public void FetchAndActivate(Action onDone)
        {
            if (_started)
            {
                return;
            }

            _started = true;
            FirebaseBootstrap.Check(available =>
            {
                if (available)
                {
                    _enableAnalytics();
                    Activate(onDone);
                }
                else
                {
                    onDone?.Invoke();
                }
            });
        }

        private async void Activate(Action onDone)
        {
            try
            {
                var sdk = FirebaseRemoteConfig.DefaultInstance;
                var current = Current;
                var fetch = AttemptFetch(sdk, current);
                if (await ConfigValues.ReadyBefore(fetch, TimeSpan.FromSeconds(3)))
                {
                    Current = ConfigValues.Merge(current, key =>
                    {
                        var value = sdk.GetValue(key);
                        return value.Source == ValueSource.RemoteValue ? value.StringValue : null;
                    }, out var foundRemote);

                    if (foundRemote)
                    {
                        Source = "remote";
                    }
                }
                else
                {
                    Debug.Log("[Baristack] Remote Config unavailable or timed out. Using bundled defaults.");
                }
            }
            catch (Exception)
            {
                Debug.Log("[Baristack] Remote Config unavailable. Using bundled defaults.");
            }

            onDone?.Invoke();
        }

        private static async Task<bool> AttemptFetch(FirebaseRemoteConfig sdk, GameConfig defaults)
        {
            try
            {
                await sdk.SetDefaultsAsync(ConfigValues.Defaults(defaults));
                await sdk.SetConfigSettingsAsync(new ConfigSettings
                {
                    FetchTimeoutInMilliseconds = 3000,
                    MinimumFetchIntervalInMilliseconds = Debug.isDebugBuild ? 0UL : 43200000UL,
                });
                await sdk.FetchAndActivateAsync();
                return sdk.Info.LastFetchStatus == LastFetchStatus.Success;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
#endif
