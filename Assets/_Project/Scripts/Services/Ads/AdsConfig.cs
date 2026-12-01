using UnityEngine;

namespace Baristack.Services.Ads
{
    /// <summary>Contains only Google's Android demo identifiers for the portfolio build.</summary>
    [CreateAssetMenu(menuName = "Baristack/Ads Config")]
    public sealed class AdsConfig : ScriptableObject
    {
        public const string DemoAppId = "ca-app-pub-3940256099942544~3347511713";
        public const string DemoInterstitial = "ca-app-pub-3940256099942544/1033173712";
        public const string DemoRewarded = "ca-app-pub-3940256099942544/5224354917";

        [SerializeField] private string _androidAppId = DemoAppId;
        [SerializeField] private string _interstitial = DemoInterstitial;
        [SerializeField] private string _rewarded = DemoRewarded;

        public string AndroidAppId => _androidAppId == DemoAppId ? _androidAppId : DemoAppId;
        public string Interstitial => _interstitial == DemoInterstitial ? _interstitial : DemoInterstitial;
        public string Rewarded => _rewarded == DemoRewarded ? _rewarded : DemoRewarded;
    }
}
