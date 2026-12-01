using System;
using System.Globalization;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Shows the balance and counts up to a newly credited reward.</summary>
    public sealed class CoinCounter : MonoBehaviour
    {
        [SerializeField] private TMP_Text _amount;

        private int _displayed;
        private bool _hasDisplayed;
        private readonly char[] _digits = new char[11];
        private Tween _count;

        public void Show(int balance)
        {
            StopCounting();
            SetAmount(balance);
        }

        public void ShowReward(int balance, int reward, bool reduceMotion)
        {
            if (reduceMotion || reward <= 0)
            {
                Show(balance);
                return;
            }

            var start = (int)Math.Max(int.MinValue, (long)balance - reward);
            var delta = (long)balance - start;
            Show(start);
            _count = DOVirtual.Float(0f, 1f, 0.6f,
                    fraction => SetAmount((int)(start + (long)Math.Round(delta * (double)fraction))))
                .SetEase(Ease.OutQuad)
                .SetUpdate(true);
        }

        private void SetAmount(int amount)
        {
            if (_hasDisplayed && _displayed == amount)
            {
                return;
            }

            _hasDisplayed = true;
            _displayed = amount;
            amount.TryFormat(_digits, out var written, provider: CultureInfo.InvariantCulture);
            _amount.SetCharArray(_digits, 0, written);
        }

        private void StopCounting()
        {
            _count?.Kill();
            _count = null;
        }

        private void OnDisable() => StopCounting();
    }
}
