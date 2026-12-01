using Baristack.Core.Config;
using UnityEngine;

namespace Baristack.Services.RemoteConfig
{
    /// <summary>Serialized fallback values shared by offline and online game sessions.</summary>
    [CreateAssetMenu(menuName = "Baristack/Remote Config Defaults")]
    public sealed class RemoteConfigDefaults : ScriptableObject
    {
        [SerializeField] private int _startingCoins = 100;
        [SerializeField] private int _levelWinCoins = 10;
        [SerializeField] private int _starBonusCoins = 5;
        [SerializeField] private int _hintCost = 30;
        [SerializeField] private int _freeHints = 3;
        [SerializeField] private int _rewardedCoins = 50;
        [SerializeField] private int _interstitialMinLevel = 4;
        [SerializeField] private int _interstitialEveryNLevels = 3;
        [SerializeField] private int _hintNodeCap = GameConfig.DefaultHintNodeCap;
        [SerializeField] private bool _extraCupEnabled = true;
        [SerializeField] private string _label = "defaults";

        /// <summary>Creates the typed configuration used at startup.</summary>
        public GameConfig Read() => new GameConfig(_startingCoins, _levelWinCoins, _starBonusCoins, _hintCost,
            _freeHints, _rewardedCoins, _interstitialMinLevel, _interstitialEveryNLevels, _hintNodeCap,
            _extraCupEnabled, _label);
    }
}
