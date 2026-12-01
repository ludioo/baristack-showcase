using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Requires two distinct confirmations before erasing player progress.</summary>
    public sealed class ResetProgressPanel : UIPanel
    {
        [SerializeField] private TMP_Text _message;
        [SerializeField] private Button _confirm;
        [SerializeField] private Button _cancel;

        private Action _confirmed;
        private Action _cancelled;
        private bool _confirmedOnce;
        private float _confirmAfter;

        private void Awake()
        {
            _confirm.onClick.AddListener(Confirm);
            _cancel.onClick.AddListener(Cancel);
        }

        internal void Present(Action confirmed, Action cancelled)
        {
            _confirmed = confirmed;
            _cancelled = cancelled;
            _confirmedOnce = false;
            _confirmAfter = 0f;
            _message.text = UiText.ResetFirstQuestion;
            Show();
        }

        private void Confirm()
        {
            if (!CanReceiveInput || _confirmed == null || Time.unscaledTime < _confirmAfter)
            {
                return;
            }

            if (!_confirmedOnce)
            {
                _confirmedOnce = true;
                // Give the second warning a frame on screen before a double tap can erase progress.
                _confirmAfter = Time.unscaledTime + 0.2f;
                _message.text = UiText.ResetSecondQuestion;
                return;
            }

            var confirmed = _confirmed;
            _confirmed = null;
            _cancelled = null;
            confirmed();
        }

        private void Cancel()
        {
            if (CanReceiveInput)
            {
                _cancelled?.Invoke();
            }
        }
    }
}
