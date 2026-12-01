namespace Baristack.Services.Analytics
{
    /// <summary>Holds one recorded event for diagnostics.</summary>
    public sealed class AnalyticsRecord
    {
        public string Name { get; }
        public AnalyticsParam[] Parameters { get; }

        public AnalyticsRecord(string name, AnalyticsParam[] parameters)
        {
            Name = name;
            Parameters = parameters;
        }
    }
}
