using System;
using Baristack.Core.Puzzle;
using Baristack.Game.Content;
using DG.Tweening;
using UnityEngine;

namespace Baristack.Game.Gameplay
{
    /// <summary>Lays out up to 12 cups in 1–2 rows and refreshes from the session board.</summary>
    public sealed class BoardView : MonoBehaviour
    {
        private const float CupWidth = 150f;
        private const float CupHeight = 330f;
        private const float Gap = 36f;
        private const float RowOffset = 380f;
        private const int MaxPerRow = 6;
        private const float WinSeconds = 0.6f;

        [SerializeField] private RectTransform _cupsRoot;
        [SerializeField] private CupView _cupPrefab;
        [SerializeField] private ParticleBurst _cupSparkle;
        [SerializeField] private ParticleBurst _winStars;
        [SerializeField] private ParticleBurst _winCircles;

        private CupView[] _cups = Array.Empty<CupView>();
        private LevelSession _session;
        private DrinkCatalog _drinks;
        private Sprite _liquidBottom;
        private Sprite _liquidMid;
        private bool _showSymbols;
        private bool _reduceMotion;
        private Sequence _winWave;

        public CupView[] Cups => _cups;
        internal event Action LayoutChanged;

        public void Configure(LevelSession session, DrinkCatalog drinks, Sprite liquidBottom, Sprite liquidMid,
            bool showSymbols = true)
        {
            _session = session;
            _drinks = drinks;
            _liquidBottom = liquidBottom;
            _liquidMid = liquidMid;
            _showSymbols = showSymbols;
        }

        public void Rebuild()
        {
            ClearCups();
            if (_session == null || _session.Board == null || _cupsRoot == null || _cupPrefab == null)
            {
                return;
            }

            var count = _session.Board.CupCount;
            _cups = new CupView[count];
            var rows = count > MaxPerRow ? 2 : 1;
            var topCount = rows == 1 ? count : (count + 1) / 2;
            var bottomCount = count - topCount;

            FitCupsToBoard();

            for (var i = 0; i < count; i++)
            {
                var row = i < topCount ? 0 : 1;
                var indexInRow = row == 0 ? i : i - topCount;
                var rowCount = row == 0 ? topCount : bottomCount;
                var cup = Instantiate(_cupPrefab, _cupsRoot);
                cup.gameObject.SetActive(true);
                cup.name = "Cup_" + i;
                var rt = cup.Root;
                rt.sizeDelta = new Vector2(CupWidth, CupHeight);
                var totalW = rowCount * CupWidth + (rowCount - 1) * Gap;
                var x = -totalW * 0.5f + indexInRow * (CupWidth + Gap) + CupWidth * 0.5f;
                var y = rows == 1 ? 0f : (row == 0 ? RowOffset * 0.5f : -RowOffset * 0.5f);
                rt.anchoredPosition = new Vector2(x, y);
                cup.Bind(i, _session, _drinks, _liquidBottom, _liquidMid);
                cup.RememberRest();
                cup.Refresh(_session.Board.GetCup(i), _showSymbols);
                _cups[i] = cup;
            }
        }

        public void SlideInExtraCup(bool reduceMotion)
        {
            if (reduceMotion || _cups.Length == 0)
            {
                return;
            }

            var cup = _cups[_cups.Length - 1].Root;
            var rest = cup.anchoredPosition;
            cup.anchoredPosition = rest + Vector2.right * 46f;
            cup.DOAnchorPos(rest, 0.22f).SetEase(Ease.OutQuad);
        }

        internal void SetSymbolsVisible(bool visible)
        {
            if (_showSymbols == visible)
            {
                return;
            }

            _showSymbols = visible;
            for (var i = 0; i < _cups.Length; i++)
            {
                _cups[i]?.Refresh(_session.Board.GetCup(i), visible);
            }
        }

        public void RefreshAll()
        {
            if (_session == null || _session.Board == null)
            {
                return;
            }

            for (var i = 0; i < _cups.Length; i++)
            {
                if (_cups[i] != null)
                {
                    _cups[i].ResetPose();
                    _cups[i].Refresh(_session.Board.GetCup(i), _showSymbols);
                }
            }
        }

        internal void SetReduceMotion(bool reduceMotion, int selectedIndex)
        {
            if (_reduceMotion == reduceMotion)
            {
                return;
            }

            _reduceMotion = reduceMotion;
            SetSelected(selectedIndex);
        }

        internal void PlayCupCompletion(int index)
        {
            var cup = _cups[index];
            cup.PlayCompletion();
            _cupSparkle.SparkleAt(cup.Root.position);
        }

        internal void PlayWin(Action onComplete)
        {
            _winStars.Confetti(true);
            _winCircles.Confetti(false);
            _winWave = DOTween.Sequence().SetUpdate(true).AppendInterval(WinSeconds);
            var stagger = Mathf.Min(0.05f, 0.35f / Mathf.Max(1, _cups.Length - 1));
            for (var i = 0; i < _cups.Length; i++)
            {
                _cups[i].AddWinBeat(_winWave, i * stagger);
            }

            _winWave.OnComplete(() =>
            {
                _winWave = null;
                onComplete();
            });
        }

        internal void FinishWin() => _winWave?.Complete();

        internal void ClearJuice()
        {
            _cupSparkle?.Clear();
            _winStars?.Clear();
            _winCircles?.Clear();
            if (_winWave != null)
            {
                _winWave.Kill();
                _winWave = null;
                RefreshAll();
            }
            else
            {
                foreach (var cup in _cups)
                {
                    if (cup != null)
                    {
                        cup.StopCompletion();
                    }
                }
            }
        }

        public void SetSelected(int index)
        {
            for (var i = 0; i < _cups.Length; i++)
            {
                if (_cups[i] != null)
                {
                    _cups[i].SetSelected(i == index, _reduceMotion);
                }
            }
        }

        public void ClearSelection()
        {
            SetSelected(-1);
        }

        private void OnDisable()
        {
            _winWave?.Kill();
            _winWave = null;
        }

        private void OnRectTransformDimensionsChange() => FitCupsToBoard();

        private void FitCupsToBoard()
        {
            var count = _cups.Length;
            if (count == 0 || _cupsRoot == null)
            {
                return;
            }

            var rows = count > MaxPerRow ? 2 : 1;
            var widestRow = rows == 1 ? count : (count + 1) / 2;
            var scale = ComputeScale(widestRow, rows);
            var fit = new Vector3(scale, scale, 1f);
            if (_cupsRoot.localScale != fit)
            {
                _cupsRoot.localScale = fit;
                LayoutChanged?.Invoke();
            }
        }

        private float ComputeScale(int cupsInWidestRow, int rows)
        {
            if (cupsInWidestRow <= 0)
            {
                return 1f;
            }

            var neededW = cupsInWidestRow * CupWidth + (cupsInWidestRow - 1) * Gap;
            var parent = _cupsRoot.parent as RectTransform;
            var availW = parent != null ? parent.rect.width - 48f : 900f;
            var availH = parent != null ? parent.rect.height - 48f : 900f;
            var neededH = rows == 1 ? CupHeight : CupHeight + RowOffset;
            var sx = availW / neededW;
            var sy = availH / neededH;
            return Mathf.Clamp(Mathf.Min(sx, sy, 1f), 0.45f, 1f);
        }

        private void ClearCups()
        {
            _cups = Array.Empty<CupView>();
            if (_cupsRoot == null)
            {
                return;
            }

            for (var i = _cupsRoot.childCount - 1; i >= 0; i--)
            {
                var previous = _cupsRoot.GetChild(i).gameObject;
                previous.SetActive(false);
                Destroy(previous);
            }
        }
    }
}
