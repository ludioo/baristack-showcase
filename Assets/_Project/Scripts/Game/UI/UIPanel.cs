using Baristack.Services.Audio;
using DG.Tweening;
using UnityEngine;

namespace Baristack.Game.UI
{
    /// <summary>Owns a panel's visibility, input and reversible transition.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class UIPanel : MonoBehaviour
    {
        private const float TransitionSeconds = 0.2f;
        private const float MinScale = 0.92f;

        [SerializeField] private RectTransform _motionTarget;

        private CanvasGroup _group;
        private Transform _content;
        private Vector3 _restingScale;
        private Vector2 _restingPosition;
        private Sequence _transition;
        private bool _shown;
        private bool _inputEnabled = true;
        private bool _reduceMotion;
        private IAudioService _audio;

        public bool IsShown => _shown && isActiveAndEnabled;
        public bool CanReceiveInput => IsShown && _inputEnabled;
        protected virtual float EnterFromBelow => 0f;

        internal void BindAudio(IAudioService audio) => _audio = audio;

        protected void PlayFeedback(SfxId cue) => _audio?.Play(cue);

        internal void SetReduceMotion(bool reduceMotion)
        {
            if (_reduceMotion == reduceMotion)
            {
                return;
            }

            _reduceMotion = reduceMotion;
            if (_content != null && _shown)
            {
                _transition?.Kill();
                _group.alpha = 1f;
                _content.localScale = _restingScale;
                if (EnterFromBelow > 0f)
                {
                    _motionTarget.anchoredPosition = _restingPosition;
                }
            }
        }

        internal void SetInputEnabled(bool enabled)
        {
            CacheComponents();
            _inputEnabled = enabled;
            _group.interactable = CanReceiveInput;
            _group.blocksRaycasts = CanReceiveInput;
        }

        public virtual void Show()
        {
            if (IsShown)
            {
                return;
            }

            CacheComponents();
            var needsInitialPose = !gameObject.activeSelf || _transition == null;
            _transition?.Kill();
            if (needsInitialPose)
            {
                _group.alpha = 0f;
                _content.localScale = _reduceMotion || EnterFromBelow > 0f ? _restingScale : _restingScale * MinScale;
                if (EnterFromBelow > 0f)
                {
                    _motionTarget.anchoredPosition = _restingPosition +
                        (_reduceMotion ? Vector2.zero : Vector2.down * EnterFromBelow);
                }
            }

            _shown = true;
            gameObject.SetActive(true);
            SetInputEnabled(_inputEnabled);
            Animate(true);
            PlayFeedback(SfxId.PanelOpen);
        }

        public virtual void Hide()
        {
            if (!gameObject.activeSelf)
            {
                return;
            }

            if (!_shown)
            {
                if (_transition == null)
                {
                    gameObject.SetActive(false);
                }

                return;
            }

            _transition?.Kill();
            _shown = false;
            SetInputEnabled(false);
            Animate(false);
        }

        private void CacheComponents()
        {
            if (_group != null)
            {
                return;
            }

            _group = GetComponent<CanvasGroup>();
            _content = _motionTarget != null ? _motionTarget.transform : transform;
            _restingScale = _content.localScale;
            if (_motionTarget != null)
            {
                _restingPosition = _motionTarget.anchoredPosition;
            }
        }

        private void Animate(bool show)
        {
            // Editor setup captures can present a panel with no running tween loop.
            if (!Application.isPlaying)
            {
                _group.alpha = show ? 1f : 0f;
                _content.localScale = _restingScale;
                if (EnterFromBelow > 0f)
                {
                    _motionTarget.anchoredPosition = _restingPosition;
                }

                gameObject.SetActive(show);
                return;
            }

            _transition = DOTween.Sequence()
                .SetUpdate(true)
                .SetLink(gameObject, LinkBehaviour.KillOnDisable)
                .Append(_group.DOFade(show ? 1f : 0f, TransitionSeconds))
                .OnKill(() => _transition = null);
            if (!_reduceMotion)
            {
                if (EnterFromBelow > 0f)
                {
                    var position = _restingPosition + (show ? Vector2.zero : Vector2.down * EnterFromBelow);
                    _transition.Join(_motionTarget.DOAnchorPos(position, TransitionSeconds).SetEase(Ease.OutQuad));
                }
                else
                {
                    var scale = show ? _restingScale : _restingScale * MinScale;
                    _transition.Join(_content.DOScale(scale, TransitionSeconds).SetEase(Ease.OutQuad));
                }
            }

            if (!show)
            {
                _transition.OnComplete(() => gameObject.SetActive(false));
            }
        }
    }
}
