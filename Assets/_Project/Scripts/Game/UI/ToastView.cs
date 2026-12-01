using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Shows a short, non-blocking message above the current panel.</summary>
    public sealed class ToastView : MonoBehaviour
    {
        [SerializeField] private GameObject _bubble;
        [SerializeField] private TMP_Text _label;
        private Coroutine _dismiss;
        private Vector2 _restingPosition;

        private void Awake() => _restingPosition = ((RectTransform)_bubble.transform).anchoredPosition;

        public void Present(string message, float offset = 0f)
        {
            if (_dismiss != null)
            {
                StopCoroutine(_dismiss);
            }

            _label.text = message;
            ((RectTransform)_bubble.transform).anchoredPosition =
                _restingPosition + Vector2.down * offset;
            _bubble.SetActive(true);
            _dismiss = StartCoroutine(Dismiss());
        }

        public void Hide()
        {
            if (_dismiss != null)
            {
                StopCoroutine(_dismiss);
                _dismiss = null;
            }

            _bubble.SetActive(false);
        }

        internal void HideIf(string firstMessage, string secondMessage)
        {
            if (_bubble.activeSelf && (_label.text == firstMessage || _label.text == secondMessage))
            {
                Hide();
            }
        }

        private IEnumerator Dismiss()
        {
            yield return new WaitForSecondsRealtime(2f);
            _bubble.SetActive(false);
            _dismiss = null;
        }
    }
}
