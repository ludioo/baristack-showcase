using System;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    public sealed class LevelTile : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _indexLabel;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TMP_Text _state;
        [SerializeField] private Image[] _stars;

        private int _index;
        private bool _available;
        private bool _locked;
        private bool _reduceMotion;
        private Action<int> _selected;

        private void Awake() => _button.onClick.AddListener(Select);

        private void OnDestroy() => _button.onClick.RemoveListener(Select);

        private void OnDisable()
        {
            transform.DOKill(true);
            transform.localRotation = Quaternion.identity;
        }

        public void Bind(int index, bool available, Action<int> selected)
        {
            _index = index;
            _available = available;
            _selected = selected;
            _indexLabel.text = index.ToString();
        }

        public void Present(bool locked, int stars, bool reduceMotion)
        {
            _locked = locked;
            _reduceMotion = reduceMotion;
            _button.interactable = _available;
            _lock.SetActive(_available && locked);
            _state.text = !_available ? "!" : locked ? UiText.Locked : UiText.Rating(stars);
            for (var i = 0; i < _stars.Length; i++)
            {
                _stars[i].gameObject.SetActive(_available && !locked);
                _stars[i].color = i < stars ? RatingVisuals.Earned : RatingVisuals.Unfilled;
                _stars[i].rectTransform.localScale = Vector3.one * (i < stars ? 1f : 0.65f);
            }
        }

        private void Select()
        {
            if (_locked && !_reduceMotion)
            {
                transform.DOKill(true);
                transform.DOPunchRotation(new Vector3(0f, 0f, 5f), 0.25f, 5, 0.7f);
            }

            _selected?.Invoke(_index);
        }
    }
}
