using System;
using UnityEngine;

namespace Baristack.Services.Audio
{
    /// <summary>Plays cues through a fixed voice pool and honors mute and first-input policies.</summary>
    public sealed class AudioService : IAudioService
    {
        private readonly Action<SfxId> _play;
        private readonly Action _stopAll;
        private readonly SfxLibrary _library;
        private readonly AudioSource[] _voices;
        private bool _enabled = true;
        private bool _unlocked;
        private int _nextVoice;

        /// <summary>Uses the sources owned by the persistent bootstrap.</summary>
        public AudioService(SfxLibrary library, AudioSource[] voices, bool requiresGesture)
        {
            _library = library;
            _voices = voices;
            _play = PlayFromPool;
            _stopAll = StopPool;
            _unlocked = !requiresGesture;
        }

        internal AudioService(Action<SfxId> play, Action stopAll, bool requiresGesture = false)
        {
            _play = play;
            _stopAll = stopAll;
            _unlocked = !requiresGesture;
        }

        /// <inheritdoc/>
        public void Unlock() => _unlocked = true;

        /// <inheritdoc/>
        public void SetEnabled(bool enabled)
        {
            if (_enabled == enabled)
            {
                return;
            }

            _enabled = enabled;
            if (!enabled)
            {
                _stopAll();
            }
        }

        /// <inheritdoc/>
        public void Play(SfxId cue)
        {
            if (_enabled && _unlocked)
            {
                _play(cue);
            }
        }

        private void PlayFromPool(SfxId cue)
        {
            var clip = _library?.ClipFor(cue);
            if (clip == null || _voices == null || _voices.Length == 0)
            {
                return;
            }

            for (var i = 0; i < _voices.Length; i++)
            {
                var index = (_nextVoice + i) % _voices.Length;
                var voice = _voices[index];
                if (voice != null && !voice.isPlaying)
                {
                    voice.clip = clip;
                    voice.Play();
                    _nextVoice = (index + 1) % _voices.Length;
                    return;
                }
            }
        }

        private void StopPool()
        {
            if (_voices == null)
            {
                return;
            }

            foreach (var voice in _voices)
            {
                if (voice != null)
                {
                    voice.Stop();
                }
            }
        }
    }
}
