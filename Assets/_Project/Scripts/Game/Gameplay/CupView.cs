using System;
using Baristack.Core.Puzzle;
using Baristack.Game.Content;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Baristack.Game.Gameplay
{
    /// <summary>One cup: glass + up to 4 liquid layers with optional drink symbols. Tap → session.</summary>
    public sealed class CupView : MonoBehaviour, IPointerClickHandler
    {
        public const float LayerHeight = 58f;
        public const float LayerWidth = 104f;
        public const float LayersBottomInset = 47f;
        private const float SelectLift = 40f;

        [SerializeField] private RectTransform _root;
        [SerializeField] private Image _body;
        [SerializeField] private Image _outline;
        [SerializeField] private Image _highlight;
        [SerializeField] private Image _selectionGlow;
        [SerializeField] private RectTransform _layersRoot;
        [SerializeField] private Image[] _layerFills = Array.Empty<Image>();
        [SerializeField] private Image[] _layerSymbols = Array.Empty<Image>();

        private int _index;
        private LevelSession _session;
        private DrinkCatalog _drinks;
        private Sprite _liquidBottom;
        private Sprite _liquidMid;
        private Vector2 _restAnchored;
        private Tween _selectTween;
        private Vector2 _selectStart;
        private float _selectEndY;
        private float _selectStartScale;
        private float _selectEndScale;
        private Tween _completeTween;
        private bool _selected;
        private bool _reduceMotion;

        public int Index => _index;
        public RectTransform Root => _root != null ? _root : (RectTransform)transform;

        public void Bind(int index, LevelSession session, DrinkCatalog drinks, Sprite liquidBottom, Sprite liquidMid)
        {
            _index = index;
            _session = session;
            _drinks = drinks;
            _liquidBottom = liquidBottom;
            _liquidMid = liquidMid;
            _restAnchored = Root.anchoredPosition;
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (_session != null)
            {
                _session.OnCupTapped(_index);
            }
        }

        public void SetSelected(bool selected, bool reduceMotion)
        {
            if (_selected == selected && _reduceMotion == reduceMotion)
            {
                return;
            }

            _selected = selected;
            _reduceMotion = reduceMotion;
            if (_selectionGlow != null)
            {
                _selectionGlow.enabled = selected;
            }

            _selectTween?.Pause();
            StopCompletion();
            var targetY = _restAnchored.y + (selected ? SelectLift : 0f);
            if (reduceMotion)
            {
                Root.anchoredPosition = new Vector2(_restAnchored.x, targetY);
                Root.localScale = Vector3.one;
                return;
            }

            _selectStart = Root.anchoredPosition;
            _selectEndY = targetY;
            _selectStartScale = Root.localScale.x;
            _selectEndScale = selected ? 1.04f : 1f;
            _selectTween ??= DOVirtual.Float(0f, 1f, 1f, ApplySelection).SetEase(Ease.Linear).SetAutoKill(false).Pause();
            _selectTween.timeScale = 1f / (selected ? 0.15f : 0.12f);
            _selectTween.Restart();
        }

        private void ApplySelection(float progress)
        {
            var eased = progress * (2f - progress);
            var vertical = _selected ? eased : progress * progress;
            Root.anchoredPosition = new Vector2(_selectStart.x, Mathf.Lerp(_selectStart.y, _selectEndY, vertical));
            Root.localScale = Vector3.one * Mathf.Lerp(_selectStartScale, _selectEndScale, eased);
        }

        public void ResetPose()
        {
            _selectTween?.Pause();
            StopCompletion();
            Root.DOKill();
            Root.anchoredPosition = _restAnchored;
            Root.localRotation = Quaternion.identity;
            Root.localScale = Vector3.one;
            _selected = false;
            if (_selectionGlow != null)
            {
                _selectionGlow.enabled = false;
            }
        }

        internal void PlayCompletion()
        {
            StopCompletion();
            _completeTween = DOTween.Sequence()
                .Append(Root.DOScale(1.12f, 0.12f).SetEase(Ease.OutBack))
                .Append(Root.DOScale(1f, 0.18f).SetEase(Ease.OutQuad))
                .OnKill(() => _completeTween = null);
        }

        internal void StopCompletion()
        {
            if (_completeTween != null)
            {
                _completeTween.Kill();
                Root.localScale = Vector3.one;
            }
        }

        internal void AddWinBeat(Sequence wave, float delay)
        {
            wave.Insert(delay, Root.DOAnchorPosY(_restAnchored.y + 38f, 0.11f).SetEase(Ease.OutQuad));
            wave.Insert(delay + 0.11f, Root.DOAnchorPosY(_restAnchored.y, 0.14f).SetEase(Ease.InOutQuad));
        }

        public void RememberRest()
        {
            _restAnchored = Root.anchoredPosition;
        }

        public void Refresh(Cup cup, bool showSymbols = true)
        {
            if (cup == null || _layerFills == null)
            {
                return;
            }

            for (var i = 0; i < _layerFills.Length; i++)
            {
                var fill = _layerFills[i];
                var symbol = i < _layerSymbols.Length ? _layerSymbols[i] : null;
                if (i >= cup.Count)
                {
                    fill.enabled = false;
                    if (symbol != null)
                    {
                        symbol.enabled = false;
                    }

                    continue;
                }

                var drinkId = cup.LayerAt(i);
                var info = _drinks != null ? _drinks.FindByByteId(drinkId) : null;
                fill.enabled = true;
                fill.sprite = i == 0 ? _liquidBottom : _liquidMid;
                fill.color = info != null ? info.color : Color.magenta;
                fill.rectTransform.sizeDelta = new Vector2(LayerWidth, LayerHeight);

                if (symbol != null)
                {
                    var show = showSymbols && info != null && info.symbol != null;
                    symbol.enabled = show;
                    if (show)
                    {
                        symbol.sprite = info.symbol;
                        symbol.color = new Color(1f, 1f, 1f, 0.7f);
                    }
                }
            }
        }

        public void Shake()
        {
            _selectTween?.Pause();
            Root.DOKill(false);
            Root.anchoredPosition = _restAnchored + (_selected ? new Vector2(0f, SelectLift) : Vector2.zero);
            Root.DOShakeAnchorPos(0.25f, 12f, 20, 90f, false, true)
                .OnComplete(() =>
                {
                    Root.anchoredPosition = _restAnchored + (_selected ? new Vector2(0f, SelectLift) : Vector2.zero);
                });
        }

        private void OnDisable() => ResetPose();

        private void OnDestroy() => _selectTween?.Kill();
    }
}
