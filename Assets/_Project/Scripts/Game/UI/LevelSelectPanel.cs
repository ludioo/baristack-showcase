using System.Collections.Generic;
using Baristack.Core.Save;
using Baristack.Game.Content;
using UnityEngine;
using UnityEngine.UI;

namespace Baristack.Game.UI
{
    /// <summary>Shows available orders, prerequisite locks, and saved ratings.</summary>
    public sealed class LevelSelectPanel : UIPanel
    {
        [SerializeField] private Button _back;
        [SerializeField] private CoinCounter _coins;
        [SerializeField] private ScrollRect _scroll;
        [SerializeField] private LevelTile _template;

        private readonly List<LevelTile> _tiles = new List<LevelTile>();
        private ScreenRouter _router;

        private void Awake() => _back.onClick.AddListener(Back);

        private void OnDestroy() => _back.onClick.RemoveListener(Back);

        public void BindRouter(ScreenRouter router) => _router = router;

        public void Present(LevelCatalog catalog, SaveData progress)
        {
            _coins.Show(progress.coins);
            Show();
            if (_tiles.Count == 0)
            {
                BuildTiles(catalog);
            }

            for (var i = 0; i < _tiles.Count; i++)
            {
                var index = i + 1;
                var stars = progress.BestFor(index)?.bestStars ?? 0;
                _tiles[i].Present(index > progress.highestUnlockedLevel, stars, progress.settings.reduceMotion);
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_scroll.content);
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = 1f;
        }

        private void BuildTiles(LevelCatalog catalog)
        {
            for (var i = 0; i < catalog.Count; i++)
            {
                var index = i + 1;
                var tile = Instantiate(_template, _scroll.content);
                tile.name = "Level" + index.ToString("000");
                var available = catalog.TryLoad(index, out _);
                tile.Bind(index, available, Select);
                tile.gameObject.SetActive(true);
                _tiles.Add(tile);
            }
        }

        private void Select(int index) => _router.ShowGameplay(index);

        private void Back() => _router.ShowMainMenu();
    }
}
