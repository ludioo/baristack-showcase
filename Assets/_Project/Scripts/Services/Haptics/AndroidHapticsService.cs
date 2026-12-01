#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;

namespace Baristack.Services.Haptics
{
    /// <summary>Uses a short Android vibration when the device provides a compatible vibrator.</summary>
    public sealed class AndroidHapticsService : IHapticsService, IDisposable
    {
        private AndroidJavaObject _vibrator;
        private AndroidJavaObject _effect;
        private bool _checkedHardware;

        /// <inheritdoc/>
        public void Pulse()
        {
            try
            {
                if (!_checkedHardware)
                {
                    _checkedHardware = true;
                    Initialize();
                }

                if (_effect != null)
                {
                    _vibrator.Call("vibrate", _effect);
                }
            }
            catch (AndroidJavaException)
            {
                // Broken vendor implementations must not interrupt puzzle input.
                Dispose();
            }
        }

        private void Initialize()
        {
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            var sdk = version.GetStatic<int>("SDK_INT");
            if (sdk < 26)
            {
                return;
            }

            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            if (activity == null)
            {
                return;
            }

            if (sdk >= 31)
            {
                using var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager");
                _vibrator = manager?.Call<AndroidJavaObject>("getDefaultVibrator");
            }
            else
            {
                _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }

            if (_vibrator == null || !_vibrator.Call<bool>("hasVibrator"))
            {
                Dispose();
                return;
            }

            using var effects = new AndroidJavaClass("android.os.VibrationEffect");
            _effect = effects.CallStatic<AndroidJavaObject>("createOneShot", 20L, effects.GetStatic<int>("DEFAULT_AMPLITUDE"));
        }

        /// <summary>Releases the Java handles when the composition root is destroyed.</summary>
        public void Dispose()
        {
            _checkedHardware = true;
            _effect?.Dispose();
            _effect = null;
            _vibrator?.Dispose();
            _vibrator = null;
        }
    }
}
#endif
