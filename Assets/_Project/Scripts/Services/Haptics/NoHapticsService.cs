namespace Baristack.Services.Haptics
{
    /// <summary>Keeps feedback optional on platforms without game haptics.</summary>
    public sealed class NoHapticsService : IHapticsService
    {
        /// <inheritdoc/>
        public void Pulse()
        {
        }
    }
}
