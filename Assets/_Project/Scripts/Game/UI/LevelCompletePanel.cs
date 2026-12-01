using Baristack.Game.Gameplay;
using Baristack.Services.Audio;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Displays the recent result and lets the player continue, replay, or choose an order.</summary>
    public sealed class LevelCompletePanel : UIPanel
    {
        private const float StarInterval = 0.15f;
        private const float CoinCueDelay = 0.6f;

        [SerializeField] private TMP_Text _moves;
        [SerializeField] private TMP_Text _reward;
        [SerializeField] private CoinCounter _coins;
        [SerializeField] private TMP_Text _rating;
        [SerializeField] private Image[] _stars;
        [SerializeField] private Button _primary;
        [SerializeField] private TMP_Text _primaryLabel;
        [SerializeField] private Button _replay;
        [SerializeField] private Button _levels;
        [SerializeField] private RectTransform _coinLanding;
        [SerializeField] private RectTransform[] _rewardCoins = System.Array.Empty<RectTransform>();

        private ScreenRouter _router;
        private int _index;
        private bool _last;
        private Sequence _feedback;
        private int _balance;

        protected override float EnterFromBelow => 120f;

        private void Awake()
        {
            _primary.onClick.AddListener(Advance);
            _replay.onClick.AddListener(Replay);
            _levels.onClick.AddListener(ChooseLevel);
        }

        private void OnDestroy()
        {
            _primary.onClick.RemoveListener(Advance);
            _replay.onClick.RemoveListener(Replay);
            _levels.onClick.RemoveListener(ChooseLevel);
        }

        private void OnDisable()
        {
            StopFeedback();
        }

        public void BindRouter(ScreenRouter router) => _router = router;

        public void Present(LevelSession session, bool last, bool reduceMotion, int reward = 0, int balance = 0)
        {
            _index = session.Level.Index;
            _last = last;
            _balance = balance;
            _moves.text = UiText.MovesAndPar(session.Moves, session.Level.Par);
            _rating.text = UiText.Rating(session.Stars);
            _primaryLabel.text = last ? UiText.AllDone : UiText.Next;
            SetNavigation(true);
            Show();
            PlayFeedback(SfxId.Win);
            _reward.text = UiText.CoinReward(reward);
            StopFeedback();
            _coins.ShowReward(balance, reward, reduceMotion);
            _feedback = DOTween.Sequence().SetUpdate(true);

            for (var i = 0; i < _stars.Length; i++)
            {
                var star = _stars[i];
                var earned = i < session.Stars;
                star.color = earned ? RatingVisuals.Earned : RatingVisuals.Unfilled;
                star.rectTransform.localScale = Vector3.one * (earned ? 1f : 0.65f);
                if (!earned)
                {
                    continue;
                }

                var delay = StarInterval * i;
                _feedback.InsertCallback(delay, PlayStarCue);
                if (!reduceMotion)
                {
                    star.rectTransform.localScale = Vector3.zero;
                    _feedback.Insert(delay, star.rectTransform.DOScale(1f, 0.22f).SetEase(Ease.OutBack, 2.6f));
                }
            }

            if (reward > 0)
            {
                _feedback.InsertCallback(CoinCueDelay, PlayCoinCue);
                if (!reduceMotion)
                {
                    AddCoinFlight();
                }
            }
        }

        public override void Hide()
        {
            StopFeedback();
            if (IsShown)
            {
                _coins.Show(_balance);
            }

            base.Hide();
        }

        private void AddCoinFlight()
        {
            var flight = (RectTransform)_rewardCoins[0].parent;
            var from = (Vector2)flight.InverseTransformPoint(_reward.rectTransform.position) + Vector2.up * 23f;
            var to = (Vector2)flight.InverseTransformPoint(_coinLanding.position);
            for (var i = 0; i < _rewardCoins.Length; i++)
            {
                var coin = _rewardCoins[i];
                var control = (from + to) * 0.5f + Vector2.up * (70f + 12f * i);
                coin.anchoredPosition = from;
                var delay = i * 0.024f;
                if (i == 0)
                {
                    coin.gameObject.SetActive(true);
                }
                else
                {
                    _feedback.InsertCallback(delay, () => coin.gameObject.SetActive(true));
                }

                _feedback.Insert(delay, DOVirtual.Float(0f, 1f, 0.48f, progress =>
                    {
                        var start = Vector2.LerpUnclamped(from, control, progress);
                        var end = Vector2.LerpUnclamped(control, to, progress);
                        coin.anchoredPosition = Vector2.LerpUnclamped(start, end, progress);
                    }).SetEase(Ease.InOutQuad).OnComplete(() => coin.gameObject.SetActive(false)));
            }
        }

        private void StopFeedback()
        {
            _feedback?.Kill();
            _feedback = null;
            foreach (var coin in _rewardCoins)
            {
                coin.gameObject.SetActive(false);
            }
        }

        private void PlayStarCue() => PlayFeedback(SfxId.Star);

        private void PlayCoinCue() => PlayFeedback(SfxId.Coin);

        private void Advance()
        {
            if (!IsShown || !_primary.interactable)
            {
                return;
            }

            if (_last)
            {
                _router.ShowAllDone();
            }
            else
            {
                _router.Advance(_index);
            }
        }

        internal void SetNavigation(bool available)
        {
            _primary.interactable = available;
            _replay.interactable = available;
            _levels.interactable = available;
        }

        private void Replay()
        {
            if (IsShown && _replay.interactable)
            {
                _router.ShowGameplay(_index);
            }
        }

        private void ChooseLevel()
        {
            if (IsShown && _levels.interactable)
            {
                _router.ShowLevels();
            }
        }
    }
}
