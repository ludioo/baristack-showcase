using DG.Tweening;
using UnityEngine;

namespace Baristack.Game.UI
{
    /// <summary>Marks the source and target without intercepting touches.</summary>
    public sealed class HintCue : MonoBehaviour
    {
        [SerializeField] private RectTransform _glow;
        [SerializeField] private RectTransform _shaft;
        [SerializeField] private RectTransform _wingA;
        [SerializeField] private RectTransform _wingB;

        private RectTransform _source;
        private RectTransform _target;
        private Tween _pulse;

        public void Show(RectTransform source, RectTransform target, bool reduceMotion)
        {
            _source = source;
            _target = target;
            gameObject.SetActive(true);
            Layout();
            SetReduceMotion(reduceMotion);
        }

        internal void SetReduceMotion(bool reduceMotion)
        {
            if (!isActiveAndEnabled || _source == null)
            {
                return;
            }

            if (reduceMotion)
            {
                _pulse?.Kill();
                _pulse = null;
                _glow.localScale = Vector3.one;
            }
            else if (_pulse == null)
            {
                _glow.localScale = Vector3.one;
                _pulse = _glow.DOScale(1.06f, 0.55f).SetLoops(-1, LoopType.Yoyo).SetEase(Ease.InOutSine);
            }
        }

        internal void RefreshLayout()
        {
            if (isActiveAndEnabled && _source != null && _target != null)
            {
                Layout();
            }
        }

        private void Layout()
        {
            var from = (Vector2)transform.InverseTransformPoint(_source.position);
            var to = (Vector2)transform.InverseTransformPoint(_target.position);
            var direction = (to - from).normalized;
            var across = new Vector2(-direction.y, direction.x);
            var padding = Mathf.Min(62f, Vector2.Distance(from, to) * 0.25f);
            var tip = to - direction * padding;

            _glow.anchoredPosition = from;
            var cupSize = transform.InverseTransformVector(_source.TransformVector(_source.rect.size));
            _glow.sizeDelta = new Vector2(Mathf.Abs(cupSize.x) + 64f, Mathf.Abs(cupSize.y) + 56f);

            Line(_shaft, from + direction * padding, tip);
            Line(_wingA, tip - direction * 27f + across * 20f, tip);
            Line(_wingB, tip - direction * 27f - across * 20f, tip);
        }

        private static void Line(RectTransform graphic, Vector2 from, Vector2 to)
        {
            var delta = to - from;
            graphic.anchoredPosition = (from + to) * 0.5f;
            graphic.sizeDelta = new Vector2(delta.magnitude, 12f);
            graphic.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        private void OnDisable()
        {
            _pulse?.Kill();
            _pulse = null;
            _source = null;
            _target = null;
        }
    }
}
