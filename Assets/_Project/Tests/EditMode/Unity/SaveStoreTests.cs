using Baristack.Core.Save;
using Baristack.Game.Boot;
using Baristack.Services;
using Baristack.Services.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Baristack.Tests.EditMode.Unity
{
    public sealed class SaveStoreTests
    {
        private string _original;
        private bool _hadOriginal;

        [SetUp]
        public void PreservePlayerPrefs()
        {
            _hadOriginal = PlayerPrefs.HasKey(PlayerPrefsSaveStore.Key);
            _original = PlayerPrefs.GetString(PlayerPrefsSaveStore.Key);
            PlayerPrefs.DeleteKey(PlayerPrefsSaveStore.Key);
        }

        [TearDown]
        public void RestorePlayerPrefs()
        {
            if (_hadOriginal)
            {
                PlayerPrefs.SetString(PlayerPrefsSaveStore.Key, _original);
            }
            else
            {
                PlayerPrefs.DeleteKey(PlayerPrefsSaveStore.Key);
            }

            PlayerPrefs.Save();
        }

        [Test]
        public void PlayerPrefs_RoundTripsWinsAndSettings()
        {
            var store = new PlayerPrefsSaveStore();
            var context = new GameContext(ServiceFactory.CreateStubs(), store);
            Assert.That(store.RecoveredOnLoad, Is.False);
            context.Progress.RecordWin(1, 3, 3, 30);
            context.UpdateSettings(new SaveSettings { reduceMotion = true });

            var result = new PlayerPrefsSaveStore().Load();
            Assert.That(result.highestUnlockedLevel, Is.EqualTo(2));
            Assert.That(result.BestFor(1).bestStars, Is.EqualTo(3));
            Assert.That(result.settings.reduceMotion, Is.True);
            Assert.That(result.firstOpenUtc, Is.EqualTo(context.Progress.firstOpenUtc));
        }

        [Test]
        public void PlayerPrefs_RecoversCorruptJsonOnce()
        {
            PlayerPrefs.SetString(PlayerPrefsSaveStore.Key, "{ corrupt json");
            LogAssert.Expect(LogType.Warning, "[Baristack] Invalid save data. Created a new profile.");
            var store = new PlayerPrefsSaveStore();
            var recovered = store.Load();
            Assert.That(store.RecoveredOnLoad, Is.True);
            Assert.That(recovered.highestUnlockedLevel, Is.EqualTo(1));

            var later = new PlayerPrefsSaveStore();
            Assert.That(later.Load().firstOpenUtc, Is.EqualTo(recovered.firstOpenUtc));
            Assert.That(later.RecoveredOnLoad, Is.False);
        }

        [Test]
        public void ApplicationPause_PersistsTheCurrentSnapshotOnlyWhenPaused()
        {
            var gameObject = new GameObject("Save pause fixture");
            gameObject.SetActive(false);
            try
            {
                var bootstrap = gameObject.AddComponent<Bootstrap>();
                var store = new InMemorySaveStore();
                bootstrap.BindSaveStore(store);
                bootstrap.Context.Progress.settings.sfx = false;

                bootstrap.OnApplicationPause(false);
                Assert.That(store.Load().settings.sfx, Is.True);
                bootstrap.OnApplicationPause(true);
                Assert.That(store.Load().settings.sfx, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void InMemoryStore_LoadReturnsIndependentSnapshot()
        {
            var memory = new InMemorySaveStore();
            var save = SaveData.CreateNew();
            memory.Save(save);
            save.RecordWin(1, 3, 3, 30);
            Assert.That(memory.Load().highestUnlockedLevel, Is.EqualTo(1));
        }
    }
}
