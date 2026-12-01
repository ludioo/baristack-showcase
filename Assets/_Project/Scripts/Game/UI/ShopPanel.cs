using Baristack.Services.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Offers optional demo rewards and a persistent interstitial preference.</summary>
    public sealed class ShopPanel : UIPanel
    {
        [SerializeField] private Button _back;
        [SerializeField] private Button _watch;
        [SerializeField] private TMP_Text _watchLabel;
        [SerializeField] private Button _removeAds;
        [SerializeField] private TMP_Text _removeAdsLabel;
        [SerializeField] private GameObject _ownedCheck;
        [SerializeField] private GameObject _confirmation;
        [SerializeField] private Button _confirm;
        [SerializeField] private Button _cancel;
        [SerializeField] private CoinCounter _coins;

        private ScreenRouter _router;

        private void Awake()
        {
            _back.onClick.AddListener(() => _router.ShowMainMenu());
            _watch.onClick.AddListener(() => _router.RequestCoins(false));
            _removeAds.onClick.AddListener(OpenConfirmation);
            _cancel.onClick.AddListener(() => _confirmation.SetActive(false));
            _confirm.onClick.AddListener(ConfirmOwnership);
        }

        public void BindRouter(ScreenRouter router) => _router = router;

        private void OpenConfirmation()
        {
            if (!_confirmation.activeSelf)
            {
                _confirmation.SetActive(true);
                PlayFeedback(SfxId.PanelOpen);
            }
        }

        public void Present()
        {
            _confirmation.SetActive(false);
            Refresh();
            Show();
        }

        public void Refresh()
        {
            var owned = _router.Context.Progress.removeAdsDemo;
            _removeAds.interactable = !owned;
            _removeAdsLabel.text = owned ? UiText.Owned : UiText.GetDemo;
            _ownedCheck.SetActive(owned);
            _watchLabel.text = UiText.FreeCoins(_router.Context.Config.RewardedCoins);
            _coins.Show(_router.Context.Wallet.Coins);
        }

        internal bool TryDismissDialog()
        {
            if (!_confirmation.activeSelf)
            {
                return false;
            }

            _confirmation.SetActive(false);
            return true;
        }

        private void ConfirmOwnership()
        {
            _confirmation.SetActive(false);
            _router.DisableInterstitials();
            Refresh();
        }
    }
}
