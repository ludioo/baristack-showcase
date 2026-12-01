namespace Baristack.Services.Analytics
{
    /// <summary>Records actions without a dependency on platform analytics APIs.</summary>
    public interface IAnalyticsService
    {
        /// <summary>Records one named occurrence with its documented parameters.</summary>
        void LogEvent(string name, params AnalyticsParam[] parameters);
    }
}
