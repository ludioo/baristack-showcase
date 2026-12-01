using Baristack.Core.Config;
using Baristack.Services.Ads;
using Baristack.Services.Analytics;
using Baristack.Services.Audio;
using Baristack.Services.Haptics;
using Baristack.Services.RemoteConfig;
using Baristack.Services.Save;
using UnityEngine;

namespace Baristack.Services
{
    /// <summary>Picks service implementations at the composition root.</summary>
    public static class ServiceFactory
    {
        /// <summary>Services used by a single game context.</summary>
        public sealed class Stubs
        {
            public IAdsService Ads { get; }
            public IAnalyticsService Analytics { get; }
            public DebugAnalyticsService AnalyticsHistory { get; }
            public IRemoteConfigService RemoteConfig { get; }
            public IAudioService Audio { get; }
            public IHapticsService Haptics { get; }

            internal Stubs(GameConfig defaults, IAdsService ads, IAnalyticsService analytics = null,
                IRemoteConfigService remoteConfig = null, IAudioService audio = null, IHapticsService haptics = null)
            {
                Ads = ads ?? new MockAdsService();
                AnalyticsHistory = new DebugAnalyticsService();
                Analytics = analytics ?? AnalyticsHistory;
                Audio = audio ?? new NoAudioService();
                Haptics = haptics ?? new NoHapticsService();
#if UNITY_ANDROID && !UNITY_EDITOR && BARISTACK_FIREBASE
                RemoteConfig = remoteConfig ?? new FirebaseRemoteConfigService(defaults,
                    () => AnalyticsHistory.ForwardTo(new FirebaseAnalyticsService()));
#else
                RemoteConfig = remoteConfig ?? new LocalRemoteConfigService(defaults);
#endif
            }
        }

        /// <summary>Composes the services for the current player and platform.</summary>
        public static Stubs CreateStubs(RemoteConfigDefaults defaults = null, AdsConfig adsConfig = null,
            SfxLibrary sfx = null, AudioSource[] voices = null)
            => new Stubs(defaults != null ? defaults.Read() : GameConfig.Defaults, CreateAds(adsConfig),
                audio: CreateAudio(sfx, voices), haptics: CreateHaptics());

        private static IAudioService CreateAudio(SfxLibrary sfx, AudioSource[] voices)
        {
            if (sfx == null)
            {
                return new NoAudioService();
            }

#if UNITY_WEBGL && !UNITY_EDITOR
            return new AudioService(sfx, voices, requiresGesture: true);
#else
            return new AudioService(sfx, voices, requiresGesture: false);
#endif
        }

        private static IHapticsService CreateHaptics()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidHapticsService();
#else
            return new NoHapticsService();
#endif
        }

        private static IAdsService CreateAds(AdsConfig config)
        {
#if UNITY_ANDROID && !UNITY_EDITOR && BARISTACK_GMA
            if (config != null)
            {
                return new AdMobAdsService(config);
            }
#endif
            return new MockAdsService();
        }

        /// <summary>Creates the local player save store used by Android, WebGL, and the Editor.</summary>
        public static ISaveStore CreateSaveStore() => new PlayerPrefsSaveStore();

        /// <summary>Creates local services for a specified configuration, such as a QA fixture.</summary>
        public static Stubs CreateStubs(GameConfig config, IAdsService ads = null, IAnalyticsService analytics = null,
            IRemoteConfigService remoteConfig = null, IAudioService audio = null, IHapticsService haptics = null)
            => new Stubs(config ?? GameConfig.Defaults, ads, analytics, remoteConfig, audio, haptics);
    }
}
