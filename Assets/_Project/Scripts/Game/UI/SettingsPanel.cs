using Baristack.Core.Save;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Shows the saved player preferences and persists user changes.</summary>
    public sealed class SettingsPanel : UIPanel
    {
        [SerializeField] private Toggle _sfx;
        [SerializeField] private Toggle _music;
        [SerializeField] private Toggle _haptics;
        [SerializeField] private Toggle _symbols;
        [SerializeField] private Toggle _reduceMotion;
        [SerializeField] private GameObject _hapticsRow;

        private ScreenRouter _router;

        private void Awake()
        {
            _sfx.onValueChanged.AddListener(UpdateSettings);
            _haptics.onValueChanged.AddListener(UpdateSettings);
            _symbols.onValueChanged.AddListener(UpdateSettings);
            _reduceMotion.onValueChanged.AddListener(UpdateSettings);
        }

        internal void Present(ScreenRouter router)
        {
            _router = router;
            var settings = router.Context.Progress.settings;
            _sfx.SetIsOnWithoutNotify(settings.sfx);
            _music.SetIsOnWithoutNotify(false);
            _music.interactable = false;
            _haptics.SetIsOnWithoutNotify(settings.haptics);
            _symbols.SetIsOnWithoutNotify(settings.drinkSymbols);
            _reduceMotion.SetIsOnWithoutNotify(settings.reduceMotion);
#if UNITY_ANDROID && !UNITY_EDITOR
            _hapticsRow.SetActive(true);
#else
            _hapticsRow.SetActive(false);
#endif
            Show();
        }

        private void UpdateSettings(bool _)
        {
            if (_router == null || !CanReceiveInput)
            {
                return;
            }

            _router.UpdateSettings(new SaveSettings
            {
                sfx = _sfx.isOn,
                music = _router.Context.Progress.settings.music,
                haptics = _haptics.isOn,
                drinkSymbols = _symbols.isOn,
                reduceMotion = _reduceMotion.isOn,
            });
        }
    }
}
