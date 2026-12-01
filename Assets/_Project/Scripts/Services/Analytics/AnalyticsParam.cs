namespace Baristack.Services.Analytics
{
    /// <summary>A name and typed value passed to the selected analytics transport.</summary>
    public readonly struct AnalyticsParam
    {
        public string Name { get; }
        public long Integer { get; }
        public string Text { get; }
        public bool IsText => Text != null;

        public AnalyticsParam(string name, long value)
        {
            Name = name;
            Integer = value;
            Text = null;
        }

        public AnalyticsParam(string name, string value)
        {
            Name = name;
            Integer = 0;
            Text = value ?? string.Empty;
        }
    }
}
