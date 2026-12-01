using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Starts or resumes progression and opens the level list.</summary>
    public sealed class MainMenuPanel : UIPanel
    {
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _playLabel;
        [SerializeField] private Button _levelsButton;
        [SerializeField] private Button _shopButton;
        [SerializeField] private Button _settingsButton;
        [SerializeField] private CoinCounter _coins;
        [SerializeField] private ScreenRouter _router;

        private void Awake()
        {
            _playButton.onClick.AddListener(Play);
            _levelsButton.onClick.AddListener(OpenLevels);
            _shopButton.onClick.AddListener(OpenShop);
            _settingsButton.onClick.AddListener(OpenSettings);
        }

        private void OnDestroy()
        {
            _playButton.onClick.RemoveListener(Play);
            _levelsButton.onClick.RemoveListener(OpenLevels);
            _shopButton.onClick.RemoveListener(OpenShop);
            _settingsButton.onClick.RemoveListener(OpenSettings);
        }

        public void BindRouter(ScreenRouter router) => _router = router;

        public void Present(string playText)
        {
            _playLabel.text = playText;
            RefreshBalance();
            Show();
        }

        internal void RefreshBalance() => _coins.Show(_router.Context.Wallet.Coins);

        private void Play() => _router.Continue();

        private void OpenLevels() => _router.ShowLevels();

        private void OpenShop() => _router.ShowShop();

        private void OpenSettings() => _router.ShowSettings();
    }
}
