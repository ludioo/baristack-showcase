using System.Text;
using Baristack.Core.Config;
using Baristack.Game.UI;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Baristack.Game.Dev
{
    /// <summary>Live-ops diagnostics and repeatable QA actions in development builds.</summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private ScreenRouter _router;
        [SerializeField] private TMP_Text _summary;
        [SerializeField] private TMP_Text _details;
        [SerializeField] private Button _win;
        [SerializeField] private Button _addCoins;
        [SerializeField] private Button _reset;
        [SerializeField] private Button _close;
        [SerializeField] private GameObject _resetDialog;
        [SerializeField] private Button _resetConfirm;
        [SerializeField] private Button _resetCancel;

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private float _frameTime;
        private float _nextRefresh;
        private bool _touchLatched;
        private readonly StringBuilder _text = new StringBuilder(1024);

        private void Awake()
        {
            _win.onClick.AddListener(WinLevel);
            _addCoins.onClick.AddListener(AddCoins);
            _reset.onClick.AddListener(() => _resetDialog.SetActive(true));
            _close.onClick.AddListener(Toggle);
            _resetConfirm.onClick.AddListener(ResetProfile);
            _resetCancel.onClick.AddListener(() => _resetDialog.SetActive(false));
        }

        private void Update()
        {
            _frameTime += (Time.unscaledDeltaTime - _frameTime) * 0.1f;
            var gesture = HasThreeFingers();
            if (Keyboard.current?.f1Key.wasPressedThisFrame == true || gesture && !_touchLatched)
            {
                Toggle();
            }

            _touchLatched = gesture;
            if (_panel.activeSelf && Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
            }
        }

        internal void Toggle()
        {
            _resetDialog.SetActive(false);
            _panel.SetActive(!_panel.activeSelf);
            if (_panel.activeSelf)
            {
                Refresh();
            }
        }

        private static bool HasThreeFingers()
        {
            var screen = Touchscreen.current;
            if (screen == null)
            {
                return false;
            }

            var active = 0;
            foreach (var touch in screen.touches)
            {
                if (touch.press.isPressed && ++active == 3)
                {
                    return true;
                }
            }

            return false;
        }

        private void Refresh()
        {
            var context = _router.Context;
            if (context == null)
            {
                return;
            }

            _nextRefresh = Time.unscaledTime + 0.3f;
            var source = context.Services.RemoteConfig.Source;
            var ads = context.Services.Ads;
            var fps = _frameTime > 0f ? 1f / _frameTime : 0f;
            _summary.text = $"{fps:0} fps   {_frameTime * 1000f:0.0} ms\nConfig: {source}   Rewarded: {(ads.IsRewardedReady ? "ready" : "unavailable")}";
            _win.interactable = _router.Gameplay.isActiveAndEnabled && !_router.Gameplay.Session.IsWon;

            _text.Clear();
            _text.AppendLine("Recent events");
            var events = context.Services.AnalyticsHistory.Snapshot();
            if (events.Length == 0)
            {
                _text.AppendLine("No events yet");
            }

            for (var i = events.Length - 1; i >= Mathf.Max(0, events.Length - 10); i--)
            {
                var entry = events[i];
                _text.Append(entry.Name);
                foreach (var parameter in entry.Parameters)
                {
                    _text.Append("  ").Append(parameter.Name).Append('=');
                    if (parameter.IsText)
                    {
                        _text.Append(parameter.Text);
                    }
                    else
                    {
                        _text.Append(parameter.Integer);
                    }
                }

                _text.AppendLine();
            }

            var config = context.Config;
            _text.AppendLine().AppendLine("Active configuration");
            Add(ConfigKeys.Label, config.Label);
            Add(ConfigKeys.HintCost, config.HintCost);
            Add(ConfigKeys.RewardedCoins, config.RewardedCoins);
            Add(ConfigKeys.StartingCoins, config.StartingCoins);
            Add(ConfigKeys.FreeHints, config.FreeHints);
            Add(ConfigKeys.LevelWinCoins, config.LevelWinCoins);
            Add(ConfigKeys.StarBonusCoins, config.StarBonusCoins);
            Add(ConfigKeys.InterstitialMinLevel, config.InterstitialMinLevel);
            Add(ConfigKeys.InterstitialEveryNLevels, config.InterstitialEveryNLevels);
            Add(ConfigKeys.HintNodeCap, config.HintNodeCap);
            Add(ConfigKeys.ExtraCupEnabled, config.ExtraCupEnabled);
            _details.text = _text.ToString();
        }

        private void Add<T>(string name, T value) => _text.Append(name).Append(": ").AppendLine(value.ToString());

        private void WinLevel()
        {
            if (_win.interactable)
            {
                _router.Gameplay.Session.ApplySolverSolution();
                Refresh();
            }
        }

        private void AddCoins()
        {
            _router.Context.Wallet.Credit(100);
            _router.Context.Persist();
            _router.RefreshVisibleEconomy();
            Refresh();
        }

        private void ResetProfile()
        {
            _resetDialog.SetActive(false);
            _router.ResetDevelopmentProfile();
            Toggle();
        }
#else
        private void Awake() => _panel.SetActive(false);
#endif
    }
}
