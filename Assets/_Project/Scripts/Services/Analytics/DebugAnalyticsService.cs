using System;
using System.Collections.Generic;

namespace Baristack.Services.Analytics
{
    /// <summary>Retains only the most recent events for the development overlay.</summary>
    public sealed class DebugAnalyticsService : IAnalyticsService
    {
        private const int Capacity = 20;
        private readonly Queue<AnalyticsRecord> _recent = new Queue<AnalyticsRecord>(Capacity);
        private IAnalyticsService _transport;

        internal void ForwardTo(IAnalyticsService transport)
        {
            _transport = transport;
            foreach (var record in _recent)
            {
                transport.LogEvent(record.Name, record.Parameters);
            }
        }

        /// <summary>Returns a snapshot from oldest to newest.</summary>
        public AnalyticsRecord[] Snapshot() => _recent.ToArray();

        /// <inheritdoc/>
        public void LogEvent(string name, params AnalyticsParam[] parameters)
        {
            if (_recent.Count == Capacity)
            {
                _recent.Dequeue();
            }

            parameters ??= Array.Empty<AnalyticsParam>();
            _recent.Enqueue(new AnalyticsRecord(name, parameters));
            _transport?.LogEvent(name, parameters);
        }
    }
}
