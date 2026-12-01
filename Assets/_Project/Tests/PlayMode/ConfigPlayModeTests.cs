using System;
using System.Collections;
using Baristack.Core.Config;
using Baristack.Game.Boot;
using Baristack.Game.Dev;
using Baristack.Game.UI;
using Baristack.Services;
using Baristack.Services.RemoteConfig;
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
    public sealed class ConfigPlayModeTests
    {
        [UnityTest]
        public IEnumerator DefaultMenuLoadsBeforeRemoteOverrideAndChargeMatchesBadge()
        {
            var remote = new DelayedConfig();
            var store = new InMemorySaveStore();
            var data = store.Load();
            data.coins = 64;
            data.freeHintsLeft = 0;
            store.Save(data);

            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            var context = new GameContext(ServiceFactory.CreateStubs(GameConfig.Defaults, remoteConfig: remote), store);
            router.BindContext(context);
            context.FetchRemoteConfig();
            router.ShowMainMenu();
            Assert.That(router.MainMenu.isActiveAndEnabled, Is.True);
            router.ShowGameplay(1);

            var hint = router.Gameplay.transform.Find("HintButton").GetComponent<Button>();
            var badge = hint.transform.Find("Cost").GetComponent<TMP_Text>();
            Assert.That(badge.text, Is.EqualTo("30"));
            EvidenceFrame.Capture("config-local-price");
            remote.Apply(new GameConfig(hintCost: 20, label: "rc-test-1"));
            Assert.That(badge.text, Is.EqualTo("20"));
            Assert.That(store.Load().coins, Is.EqualTo(64));
            EvidenceFrame.Capture("config-remote-price");

            hint.onClick.Invoke();
            var deadline = Time.realtimeSinceStartup + 3f;
            while (store.Load().coins == 64 && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.That(store.Load().coins, Is.EqualTo(44));
            var overlay = Object.FindFirstObjectByType<DevOverlay>();
            overlay.Toggle();
            var panel = overlay.transform.Find("Panel");
            Assert.That(panel.Find("Summary").GetComponent<TMP_Text>().text, Does.Contain("Config: remote"));
            Assert.That(panel.Find("Recent/Content/Details").GetComponent<TMP_Text>().text, Does.Contain("rc-test-1"));
            yield return null;
            EvidenceFrame.Capture("config-remote-overlay");
        }

        [UnityTest]
        public IEnumerator UnavailableRemoteConfigKeepsTheLocalPriceAndPlayAvailable()
        {
            var remote = new DelayedConfig();
            var store = new InMemorySaveStore();
            var profile = store.Load();
            profile.freeHintsLeft = 0;
            store.Save(profile);
            yield return SceneManager.LoadSceneAsync("Main");
            yield return null;
            var router = Object.FindFirstObjectByType<ScreenRouter>();
            var context = new GameContext(ServiceFactory.CreateStubs(GameConfig.Defaults, remoteConfig: remote), store);
            router.BindContext(context);
            context.FetchRemoteConfig();

            router.MainMenu.transform.Find("PlayButton").GetComponent<Button>().onClick.Invoke();
            remote.StayOnDefaults();
            var hint = router.Gameplay.transform.Find("HintButton").GetComponent<Button>();
            Assert.That(hint.transform.Find("Cost").GetComponent<TMP_Text>().text, Is.EqualTo("30"));
            Assert.That(context.Services.RemoteConfig.Source, Is.EqualTo("defaults"));
            hint.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.That(store.Load().coins, Is.EqualTo(70));
            EvidenceFrame.Capture("config-default-hint");
        }

        private sealed class DelayedConfig : IRemoteConfigService
        {
            private Action _completed;
            public GameConfig Current { get; private set; } = GameConfig.Defaults;
            public string Source { get; private set; } = "defaults";

            public void FetchAndActivate(Action onDone) => _completed = onDone;

            public void StayOnDefaults() => _completed?.Invoke();

            public void Apply(GameConfig current)
            {
                Current = current;
                Source = "remote";
                _completed?.Invoke();
            }
        }
    }
}
