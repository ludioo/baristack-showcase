#if UNITY_ANDROID && !UNITY_EDITOR && BARISTACK_FIREBASE
using Firebase.Analytics;

namespace Baristack.Services.Analytics
{
    /// <summary>Sends the documented typed event parameters through Firebase on Android.</summary>
    public sealed class FirebaseAnalyticsService : IAnalyticsService
    {
        /// <inheritdoc/>
        public void LogEvent(string name, params AnalyticsParam[] parameters)
        {
            var converted = new Parameter[parameters.Length];
            for (var i = 0; i < parameters.Length; i++)
            {
                var entry = parameters[i];
                converted[i] = entry.IsText ? new Parameter(entry.Name, entry.Text) : new Parameter(entry.Name, entry.Integer);
            }

            FirebaseAnalytics.LogEvent(name, converted);
        }
    }
}
#endif
