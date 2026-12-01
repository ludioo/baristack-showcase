using System;
using System.Collections;
using Baristack.Core.Config;
using Baristack.Game.Boot;
using Baristack.Game.Gameplay;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.Ads;
using Baristack.Services.Save;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Baristack.Tests.PlayMode
{
    public sealed class AdPlayModeTests
    {
        [UnityTest]
        public IEnumerator MockShopRewardsAndDemoOwnershipPersist()
        {
            var store = NewStore(0);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store);
            Press(router.MainMenu, "ShopButton");
            EvidenceFrame.Capture("shop");
            Press(router.Shop, "FreeCoins/WatchAd");
            Assert.That(router.DemoAd.IsShown, Is.True, "Demo opens on the same tap.");
            EvidenceFrame.Capture("demo-ad");
            Press(router.DemoAd, "Card/Close");
            Assert.That(store.Load().coins, Is.Zero);
            Assert.That(Toast(router), Is.EqualTo(UiText.AdClosedEarly));
            EvidenceFrame.Capture("demo-cancelled");

            Press(router.Shop, "FreeCoins/WatchAd");
            yield return WaitForAd(router);
            Assert.That(store.Load().coins, Is.EqualTo(50));
            Assert.That(Toast(router), Is.EqualTo(UiText.RewardGranted));
            Press(router.Shop, "RemoveAds/GetDemo");
            EvidenceFrame.Capture("remove-ads-confirm");
            Press(router.Shop, "RemoveAdsConfirm/Card/Confirm");
            Assert.That(store.Load().removeAdsDemo, Is.True);
            Assert.That(router.Shop.transform.Find("RemoveAds/GetDemo/OwnedCheck").gameObject.activeInHierarchy, Is.True);
            EvidenceFrame.Capture("shop-owned");
        }

        [UnityTest]
        public IEnumerator MockShortageAndExtraCup_ReturnToTheSameBoardAndRespectRestart()
        {
            var store = NewStore(0);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store);
            Press(router.MainMenu, "PlayButton");
            var gameplay = router.Gameplay;
            var board = gameplay.GetComponentInChildren<BoardView>();
            var session = gameplay.Session;
            var initialCount = session.Board.CupCount;

            Press(gameplay, "HintButton");
            Assert.That(gameplay.transform.Find("CoinShortage").gameObject.activeInHierarchy, Is.True);
            AssertModalCovers(gameplay, "CoinShortage", "ExtraCup");
            EvidenceFrame.Capture("shortage-watch-ad");
            Press(gameplay, "CoinShortage/Card/WatchAd");
            yield return WaitForAd(router);
            Assert.That(store.Load().coins, Is.EqualTo(50));
            Assert.That(gameplay.transform.Find("CoinShortage").gameObject.activeInHierarchy, Is.False);
            Assert.That(session.Moves, Is.Zero);

            Press(gameplay, "ExtraCup");
            yield return WaitForAd(router);
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount + 1));
            Assert.That(session.Board.GetCup(initialCount).IsEmpty, Is.True);
            Assert.That(Button(gameplay, "ExtraCup").interactable, Is.False);
            EvidenceFrame.Capture("extra-cup-used");
            board.Cups[0].OnPointerClick(null);
            board.Cups[initialCount].OnPointerClick(null);
            Assert.That(session.Moves, Is.EqualTo(1), "Extra cup request plus source and target is three taps.");
            yield return new WaitForSecondsRealtime(0.5f);
            Press(gameplay, "UndoButton");
            Assert.That(session.UsedExtraCup, Is.True);
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount + 1));
            Press(gameplay, "RestartButton");
            AssertModalCovers(gameplay, "RestartDialog", "HintButton");
            Press(gameplay, "RestartDialog/Card/Confirm");
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount));
            Assert.That(Button(gameplay, "ExtraCup").interactable, Is.True);
        }

        [UnityTest]
        public IEnumerator FakeAds_IgnoreFailedOrStaleRewardsAndDuplicateNext()
        {
            var store = NewStore(0, 4);
            var ads = new FakeAds();
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store, ads);
            router.ShowGameplay(4);
            var gameplay = router.Gameplay;
            var session = gameplay.Session;
            var initialCount = session.Board.CupCount;
            Press(gameplay, "ExtraCup");
            Assert.That(Toast(router), Is.EqualTo(UiText.AdUnavailable));
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount));
            EvidenceFrame.Capture("ad-unavailable");

            ads.IsRewardedReady = true;
            Press(gameplay, "ExtraCup");
            var stale = ads.Reward;
            session.Restart();
            stale(AdResult.Rewarded);
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount));
            Press(gameplay, "ExtraCup");
            var active = ads.Reward;
            stale(AdResult.Rewarded);
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount));
            active(AdResult.Rewarded);
            active(AdResult.Rewarded);
            Assert.That(session.Board.CupCount, Is.EqualTo(initialCount + 1));

            session.ApplySolverSolution();
            Assert.That(store.Load().levelsSinceInterstitial, Is.EqualTo(3));
            Press(router.LevelComplete, "Card/NextButton");
            Press(router.LevelComplete, "Card/NextButton");
            Assert.That(ads.InterstitialRequests, Is.EqualTo(1));
            Assert.That(session.Level.Index, Is.EqualTo(5));
            Assert.That(store.Load().levelsSinceInterstitial, Is.EqualTo(3));

            router.DisableInterstitials();
            router.ShowGameplay(4);
            session.ApplySolverSolution();
            Press(router.LevelComplete, "Card/NextButton");
            Assert.That(ads.InterstitialRequests, Is.EqualTo(1));
            router.ShowShop();
            var before = store.Load().coins;
            Press(router.Shop, "FreeCoins/WatchAd");
            ads.Reward(AdResult.Rewarded);
            Assert.That(store.Load().coins, Is.EqualTo(before + 50));
        }

        [UnityTest]
        public IEnumerator NativeAdContractRestoresShopAndAdvancesAfterAnAcceptedInterstitialFails()
        {
            var store = NewStore(0, 4);
            var ads = new FakeAds { IsRewardedReady = true, AcceptInterstitial = true };
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store, ads);
            router.ShowShop();
            Press(router.Shop, "FreeCoins/WatchAd");
            ads.Reward(AdResult.ClosedEarly);
            Assert.That(store.Load().coins, Is.Zero);
            Assert.That(Toast(router), Is.EqualTo(UiText.AdClosedEarly));
            Assert.That(router.Shop.isActiveAndEnabled, Is.True);
            yield return null;
            EvidenceFrame.Capture("android-contract-shop-retry");

            Press(router.Shop, "FreeCoins/WatchAd");
            var earned = ads.Reward;
            earned(AdResult.Rewarded);
            earned(AdResult.Rewarded);
            Assert.That(store.Load().coins, Is.EqualTo(50));
            Assert.That(Toast(router), Is.EqualTo(UiText.RewardGranted));
            Assert.That(Button(router.Shop, "FreeCoins/WatchAd").interactable, Is.True);
            yield return null;
            EvidenceFrame.Capture("android-contract-shop-success");

            router.ShowGameplay(4);
            router.Gameplay.Session.ApplySolverSolution();
            yield return null;
            EvidenceFrame.Capture("android-contract-level-complete");
            Press(router.LevelComplete, "Card/NextButton");
            Press(router.LevelComplete, "Card/NextButton");
            Assert.That(ads.InterstitialRequests, Is.EqualTo(1));
            Assert.That(router.LevelComplete.isActiveAndEnabled, Is.True);
            ads.Interstitial(false);
            ads.Interstitial(false);
            Assert.That(router.Gameplay.isActiveAndEnabled, Is.True);
            Assert.That(router.Gameplay.Session.Level.Index, Is.EqualTo(5));
            Assert.That(store.Load().levelsSinceInterstitial, Is.EqualTo(3));
            yield return null;
            EvidenceFrame.Capture("android-contract-next-recovered");
        }

        [UnityTest]
        public IEnumerator ExtraCup_ReflowsTwoRowsAndHidesWhenDisabled()
        {
            var store = NewStore(100, 25);
            var ads = new FakeAds { IsRewardedReady = true };
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store, ads);
            router.ShowGameplay(25);
            var count = router.Gameplay.Session.Board.CupCount;
            Assert.That(count, Is.GreaterThanOrEqualTo(7));
            Press(router.Gameplay, "ExtraCup");
            ads.Reward(AdResult.Rewarded);
            Assert.That(router.Gameplay.Session.Board.CupCount, Is.EqualTo(count + 1));
            yield return null;
            EvidenceFrame.Capture("extra-cup-two-rows");

            router.BindContext(new GameContext(ServiceFactory.CreateStubs(new GameConfig(extraCupEnabled: false)), store));
            router.ShowGameplay(25);
            Assert.That(router.Gameplay.transform.Find("ExtraCup").gameObject.activeSelf, Is.False);
        }

        [UnityTest]
        public IEnumerator MockInterstitialLogsAndResetsPacingWithoutShowingDemo()
        {
            var store = NewStore(0, 4);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Bind(store);
            router.ShowGameplay(4);
            router.Gameplay.Session.ApplySolverSolution();
            LogAssert.Expect(LogType.Log, "[Baristack] Simulated interstitial: level_next");
            Press(router.LevelComplete, "Card/NextButton");
            Assert.That(router.Gameplay.Session.Level.Index, Is.EqualTo(5));
            Assert.That(router.DemoAd.IsShown, Is.False);
            Assert.That(store.Load().levelsSinceInterstitial, Is.Zero);
        }

        private static void AssertModalCovers(UIPanel panel, string modalName, string underneath)
        {
            Canvas.ForceUpdateCanvases();
            var covered = panel.transform.Find(underneath);
            var modal = panel.transform.Find(modalName);
            var blocker = modal.GetComponent<Image>();
            var modalRect = (RectTransform)modal;
            var localPoint = modalRect.InverseTransformPoint(covered.position);
            Assert.That(modal.GetSiblingIndex(), Is.GreaterThan(covered.GetSiblingIndex()));
            Assert.That(modalRect.rect.Contains(localPoint), Is.True, $"{modalName} must cover {underneath}");
            Assert.That(blocker.raycastTarget, Is.True);
            var camera = panel.GetComponentInParent<Canvas>().worldCamera;
            var pointer = RectTransformUtility.WorldToScreenPoint(camera, covered.position);
            Assert.That(blocker.Raycast(pointer, camera), Is.True);
        }

        private static IEnumerator WaitForAd(ScreenRouter router)
        {
            var started = Time.realtimeSinceStartup;
            while (router.DemoAd.IsShown && Time.realtimeSinceStartup - started < 4.5f)
            {
                yield return null;
            }

            Assert.That(router.DemoAd.IsShown, Is.False);
            Assert.That(Time.realtimeSinceStartup - started, Is.InRange(2.8f, 4.4f));
        }

        private static InMemorySaveStore NewStore(int coins, int unlocked = 1)
        {
            var store = new InMemorySaveStore();
            var data = store.Load();
            data.coins = coins;
            data.freeHintsLeft = 0;
            data.highestUnlockedLevel = unlocked;
            data.levelsSinceInterstitial = unlocked == 4 ? 2 : 0;
            store.Save(data);
            return store;
        }

        private static ScreenRouter Bind(InMemorySaveStore store, IAdsService ads = null)
        {
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            router.BindContext(new GameContext(ServiceFactory.CreateStubs(GameConfig.Defaults, ads), store));
            router.ShowMainMenu();
            return router;
        }

        private static void Press(UIPanel panel, string path) => Button(panel, path).onClick.Invoke();

        private static Button Button(UIPanel panel, string path) => panel.transform.Find(path).GetComponent<Button>();

        private static string Toast(ScreenRouter router) =>
            router.transform.parent.Find("Toast/Bubble/Label").GetComponent<TMP_Text>().text;

        private sealed class FakeAds : IAdsService
        {
            public bool IsRewardedReady { get; set; }
            public Action<AdResult> Reward { get; private set; }
            public int InterstitialRequests { get; private set; }
            public bool AcceptInterstitial { get; set; }
            public Action<bool> Interstitial { get; private set; }

            public void Initialize()
            {
            }

            public void ShowRewarded(string placement, Action<AdResult> completed) => Reward = completed;

            public bool TryShowInterstitial(string placement, Action<bool> completed)
            {
                InterstitialRequests++;
                Interstitial = completed;
                return AcceptInterstitial;
            }
        }
    }
}
