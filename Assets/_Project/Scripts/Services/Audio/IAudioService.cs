namespace Baristack.Services.Audio
{
    /// <summary>Plays optional feedback without exposing audio sources to gameplay.</summary>
    public interface IAudioService
    {
        /// <summary>Allows future cues after the first player gesture on platforms that require it.</summary>
        void Unlock();

        /// <summary>Applies the saved sound preference and stops any active cues when muted.</summary>
        void SetEnabled(bool enabled);

        /// <summary>Requests a sound if playback is enabled and unlocked.</summary>
        void Play(SfxId cue);
    }
}
