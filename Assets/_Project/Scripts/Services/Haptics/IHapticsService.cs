namespace Baristack.Services.Haptics
{
    /// <summary>Provides optional tactile feedback for successful pours and completed cups.</summary>
    public interface IHapticsService
    {
        /// <summary>Plays a brief pulse if the platform and device support it.</summary>
        void Pulse();
    }
}
