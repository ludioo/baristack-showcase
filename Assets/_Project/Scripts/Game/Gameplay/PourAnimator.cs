using System;
using Baristack.Core.Puzzle;
using DG.Tweening;
using UnityEngine;

namespace Baristack.Game.Gameplay
{
    /// <summary>DOTween pour: lift → jump to target → tilt → return → refresh. Kills on disable.</summary>
    public sealed class PourAnimator : MonoBehaviour
    {
        [SerializeField] private BoardView _boardView;

        private const float LiftDuration = 0.08f;
        private const float TravelDuration = 0.18f;
        private const float ReturnDuration = 0.09f;
        private const float StandardDuration = LiftDuration + TravelDuration + ReturnDuration;
        private const float ReduceMotionDuration = 0.20f;

        private Tween _progress;
        private RectTransform _source;
        private Vector2 _start;
        private Vector2 _target;
        private bool _reduceMotion;
        private Action _onComplete;

        public void Play(Move move, bool reduceMotion, Action onComplete)
        {
            KillActive();
            if (_boardView == null || move.Amount <= 0)
            {
                onComplete?.Invoke();
                return;
            }

            var cups = _boardView.Cups;
            if (move.From < 0 || move.From >= cups.Length || move.To < 0 || move.To >= cups.Length)
            {
                onComplete?.Invoke();
                return;
            }

            var from = cups[move.From];
            var to = cups[move.To];
            if (from == null || to == null)
            {
                onComplete?.Invoke();
                return;
            }

            from.ResetPose();
            _source = from.Root;
            _start = _source.anchoredPosition;
            _target = to.Root.anchoredPosition + new Vector2(0f, 120f);
            _reduceMotion = reduceMotion;
            _onComplete = onComplete;

            // Reuse one tween across pours. The cup, endpoints and motion mode vary per move.
            _progress ??= DOVirtual.Float(0f, 1f, 1f, ApplyPose).SetEase(Ease.Linear)
                .SetAutoKill(false).Pause().OnComplete(CompletePour);
            _progress.timeScale = 1f / (reduceMotion ? ReduceMotionDuration : StandardDuration);
            _progress.Restart();
        }

        private void ApplyPose(float progress)
        {
            if (_source == null)
            {
                return;
            }

            Vector2 position;
            float angle;
            if (_reduceMotion)
            {
                var travel = progress <= 0.5f ? progress * 2f : (1f - progress) * 2f;
                position = Vector2.Lerp(_start, _target, travel);
                angle = -25f * travel;
            }
            else
            {
                var elapsed = progress * StandardDuration;
                var lifted = _start + new Vector2(0f, 40f);
                if (elapsed <= LiftDuration)
                {
                    position = Vector2.Lerp(_start, lifted, OutQuad(elapsed / LiftDuration));
                    angle = 0f;
                }
                else if (elapsed <= LiftDuration + TravelDuration)
                {
                    var travel = OutQuad((elapsed - LiftDuration) / TravelDuration);
                    var jump = travel <= 0.5f ? travel * 2f : (1f - travel) * 2f;
                    position = new Vector2(
                        Mathf.Lerp(lifted.x, _target.x, travel),
                        Mathf.Lerp(lifted.y, _target.y, OutQuad(travel)) + 80f * OutQuad(jump));
                    angle = -55f * travel;
                }
                else
                {
                    var settle = Mathf.Clamp01((elapsed - LiftDuration - TravelDuration) / ReturnDuration);
                    position = Vector2.Lerp(_target, _start, settle * settle);
                    angle = Mathf.Lerp(-55f, 0f, OutQuad(settle));
                }
            }

            _source.anchoredPosition = position;
            _source.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        private static float OutQuad(float t) => t * (2f - t);

        private void CompletePour()
        {
            _source = null;
            var callback = _onComplete;
            _onComplete = null;
            callback?.Invoke();
        }

        internal void FinishActive()
        {
            if (_source != null)
            {
                _progress.Complete();
            }
        }

        public void Shake(int cupIndex)
        {
            var cups = _boardView != null ? _boardView.Cups : null;
            if (cups == null || cupIndex < 0 || cupIndex >= cups.Length || cups[cupIndex] == null)
            {
                return;
            }

            cups[cupIndex].Shake();
        }

        public void KillActive()
        {
            _progress?.Pause();
            _source = null;
            _onComplete = null;
        }

        private void OnDisable() => KillActive();

        private void OnDestroy() => _progress?.Kill();
    }
}
