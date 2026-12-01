using Baristack.Services.Audio;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Plays the control cue before its action changes the visible panel.</summary>
    public sealed class FeedbackButton : Button
    {
        [SerializeField] private ScreenRouter _router;

        private Tween _press;
        private Tween _tint;
        private Color _tintFrom;
        private Color _tintTo;
        private bool _pressed;

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (Application.isPlaying && transition == Transition.ColorTint && gameObject.activeInHierarchy && targetGraphic != null)
            {
                ChangeTint(state, instant);
            }
            else
            {
                base.DoStateTransition(state, instant);
            }

            var surface = targetGraphic?.rectTransform;
            if (surface == null)
            {
                return;
            }

            var pressed = state == SelectionState.Pressed &&
                _router?.Context?.Progress.settings.reduceMotion != true;
            if (pressed == _pressed && !instant)
            {
                return;
            }

            _pressed = pressed;
            _press?.Kill();
            var scale = pressed ? 0.95f : 1f;
            if (instant)
            {
                surface.localScale = Vector3.one * scale;
            }
            else
            {
                _press = surface.DOScale(scale, 0.08f).SetEase(Ease.OutQuad).SetUpdate(true);
            }
        }

        private void ChangeTint(SelectionState state, bool instant)
        {
            var palette = colors;
            var color = state switch
            {
                SelectionState.Normal => palette.normalColor,
                SelectionState.Highlighted => palette.highlightedColor,
                SelectionState.Pressed => palette.pressedColor,
                SelectionState.Selected => palette.selectedColor,
                SelectionState.Disabled => palette.disabledColor,
                _ => Color.black,
            };

            _tint?.Pause();
            _tintTo = color * palette.colorMultiplier;
            _tintFrom = targetGraphic.canvasRenderer.GetColor();
            if (instant || palette.fadeDuration <= 0f || _tintFrom == _tintTo)
            {
                targetGraphic.canvasRenderer.SetColor(_tintTo);
                return;
            }

            _tint ??= DOVirtual.Float(0f, 1f, 1f, ApplyTint).SetEase(Ease.Linear)
                .SetUpdate(true).SetAutoKill(false).Pause();
            _tint.timeScale = 1f / palette.fadeDuration;
            _tint.Restart();
        }

        private void ApplyTint(float progress)
        {
            targetGraphic.canvasRenderer.SetColor(Color.Lerp(_tintFrom, _tintTo, progress));
        }

        protected override void OnDisable()
        {
            _tint?.Pause();
            _press?.Kill();
            _press = null;
            _pressed = false;
            if (targetGraphic != null)
            {
                targetGraphic.rectTransform.localScale = Vector3.one;
            }

            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            _tint?.Kill();
            base.OnDestroy();
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                PlayClick();
            }

            base.OnPointerClick(eventData);
        }

        public override void OnSubmit(BaseEventData eventData)
        {
            PlayClick();
            base.OnSubmit(eventData);
        }

        private void PlayClick()
        {
            if (!IsActive() || !IsInteractable() || _router?.Context == null)
            {
                return;
            }

            var audio = _router.Context.Services.Audio;
            audio.Unlock();
            audio.Play(SfxId.Button);
        }
    }
}
