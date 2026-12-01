using System;
using System.Collections;
using Baristack.Services.Ads;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Completes the timed portfolio ad or returns an early-close outcome.</summary>
    public sealed class DemoAdPanel : UIPanel
    {
        [SerializeField] private Button _close;
        [SerializeField] private TMP_Text _countdown;
        [SerializeField] private Slider _progress;

        private Action<AdResult> _completed;
        private Coroutine _playback;

        private void Awake() => _close.onClick.AddListener(CloseEarly);

        internal void CloseEarly() => Finish(AdResult.ClosedEarly);

        public void Present(Action<AdResult> completed)
        {
            if (_completed != null)
            {
                completed(AdResult.Unavailable);
                return;
            }

            _completed = completed;
            Show();
            _playback = StartCoroutine(PlayCountdown());
        }

        private IEnumerator PlayCountdown()
        {
            var deadline = Time.realtimeSinceStartup + 3f;
            var shown = 0;
            while (Time.realtimeSinceStartup < deadline)
            {
                var remaining = deadline - Time.realtimeSinceStartup;
                _progress.value = 1f - remaining / 3f;
                var seconds = Mathf.CeilToInt(remaining);
                if (seconds != shown)
                {
                    shown = seconds;
                    _countdown.text = seconds.ToString();
                }

                yield return null;
            }

            _playback = null;
            Finish(AdResult.Rewarded);
        }

        private void Finish(AdResult result)
        {
            if (_playback != null)
            {
                StopCoroutine(_playback);
                _playback = null;
            }

            var completed = _completed;
            _completed = null;
            Hide();
            completed?.Invoke(result);
        }
    }
}
