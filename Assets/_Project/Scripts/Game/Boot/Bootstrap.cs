using System;
using Baristack.Services;
using Baristack.Services.Ads;
using Baristack.Services.Audio;
using Baristack.Services.RemoteConfig;
using Baristack.Services.Save;
using DG.Tweening;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Baristack.Game.Boot
{
    /// <summary>Owns the services that live across scenes.</summary>
    public sealed class Bootstrap : MonoBehaviour
    {
        [SerializeField] private RemoteConfigDefaults _configDefaults;
        [SerializeField] private AdsConfig _adsConfig;
        [SerializeField] private SfxLibrary _sfxLibrary;
        [SerializeField] private AudioSource[] _voices;

        public static Bootstrap Instance { get; private set; }
        public GameContext Context { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeTweens()
        {
            DOTween.Init(false, true, LogBehaviour.ErrorsOnly);
            DOTween.SetTweensCapacity(256, 64);
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
#if UNITY_ANDROID && !UNITY_EDITOR
            Application.targetFrameRate = 60;
#endif
            BindSaveStore(ServiceFactory.CreateSaveStore());
        }

        private void Start()
        {
            if (SceneManager.GetActiveScene().name != "Main")
            {
                SceneManager.LoadScene("Main");
            }
        }

        internal void BindSaveStore(ISaveStore store)
        {
            ReleaseFeedback();
            Context = new GameContext(ServiceFactory.CreateStubs(_configDefaults, _adsConfig, _sfxLibrary, _voices), store);
            Context.FetchRemoteConfig();
        }

        public void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                Context?.Persist();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                ReleaseFeedback();
                Instance = null;
            }
        }

        private void ReleaseFeedback()
        {
            Context?.Services.Audio.SetEnabled(false);
            if (Context?.Services.Haptics is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }
    }
}
