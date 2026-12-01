using System;
using Baristack.Core.Config;
using Baristack.Core.Economy;
using Baristack.Core.Save;
using Baristack.Services;
using Baristack.Services.Analytics;
using Baristack.Services.Save;

namespace Baristack.Game.Boot
{
    /// <summary>Runtime services and progress for the current player profile.</summary>
    public sealed class GameContext
    {
        private readonly ISaveStore _saveStore;

        public ServiceFactory.Stubs Services { get; }
        public SaveData Progress { get; private set; }
        public Wallet Wallet { get; private set; }
        public GameConfig Config => Services.RemoteConfig.Current;
        internal event Action ConfigChanged;
        public bool RecoveredSave { get; }

        public GameContext(ServiceFactory.Stubs services, ISaveStore saveStore)
        {
            Services = services;
            _saveStore = saveStore ?? throw new ArgumentNullException(nameof(saveStore));
            Progress = _saveStore.Load(Config);
            Wallet = new Wallet(Progress);
            RecoveredSave = _saveStore.RecoveredOnLoad;
            Services.Audio.SetEnabled(Progress.settings.sfx);
        }

        public void Persist() => _saveStore.Save(Progress);

        internal void FetchRemoteConfig() => Services.RemoteConfig.FetchAndActivate(() => ConfigChanged?.Invoke());

        public void UpdateSettings(SaveSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            var previous = Progress.settings;
            Progress.settings = settings;
            Services.Audio.SetEnabled(settings.sfx);
            Persist();
            RecordSetting("sfx", previous.sfx, settings.sfx);
            RecordSetting("music", previous.music, settings.music);
            RecordSetting("haptics", previous.haptics, settings.haptics);
            RecordSetting("drink_symbols", previous.drinkSymbols, settings.drinkSymbols);
            RecordSetting("reduce_motion", previous.reduceMotion, settings.reduceMotion);
        }

        internal void ResetProgress()
        {
            var settings = Progress.settings;
            Progress = SaveData.CreateNew(Config);
            Progress.settings = settings;
            Wallet = new Wallet(Progress);
            Persist();
        }

        private void RecordSetting(string setting, bool previous, bool value)
        {
            if (previous != value)
            {
                Services.Analytics.LogEvent(AnalyticsEvents.SettingsChanged,
                    new AnalyticsParam(AnalyticsKeys.Setting, setting),
                    new AnalyticsParam(AnalyticsKeys.Value, value ? 1 : 0));
            }
        }
    }
}
