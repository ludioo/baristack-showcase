using UnityEngine;

namespace Baristack.Services.Audio
{
    /// <summary>Maps the authored feedback cues to their imported clips.</summary>
    public sealed class SfxLibrary : ScriptableObject
    {
        [SerializeField] private AudioClip _tap;
        [SerializeField] private AudioClip _pour;
        [SerializeField] private AudioClip _invalid;
        [SerializeField] private AudioClip _cupComplete;
        [SerializeField] private AudioClip _win;
        [SerializeField] private AudioClip _star;
        [SerializeField] private AudioClip _coin;
        [SerializeField] private AudioClip _button;
        [SerializeField] private AudioClip _panelOpen;

        /// <summary>Returns the clip assigned to a known feedback cue.</summary>
        public AudioClip ClipFor(SfxId cue) => cue switch
        {
            SfxId.Tap => _tap,
            SfxId.Pour => _pour,
            SfxId.Invalid => _invalid,
            SfxId.CupComplete => _cupComplete,
            SfxId.Win => _win,
            SfxId.Star => _star,
            SfxId.Coin => _coin,
            SfxId.Button => _button,
            SfxId.PanelOpen => _panelOpen,
            _ => null,
        };
    }
}
