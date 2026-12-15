#nullable enable

using Microsoft.Extensions.Logging;

namespace HanumanInstitute.MvvmDialogs.Tests;

/// <summary>
/// Records every log entry at every level.
/// </summary>
public class FakeLogger<T> : ILogger<T>
{
    /// <summary>
    /// Gets the recorded entries in order.
    /// </summary>
    public List<LogEntry> Entries { get; } = [];

    /// <summary>
    /// Gets the entries with the specified event ID.
    /// </summary>
    /// <param name="eventId">The event ID to find.</param>
    public IEnumerable<LogEntry> WithEvent(int eventId) => Entries.Where(x => x.EventId == eventId);

    /// <inheritdoc />
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception, string> formatter)
    {
        var values = state as IReadOnlyList<KeyValuePair<string, object>> ?? [];
        Entries.Add(new(logLevel, eventId.Id, values.ToDictionary(x => x.Key, x => x.Value), exception));
    }

    /// <inheritdoc />
    public bool IsEnabled(LogLevel logLevel) => true;

    /// <inheritdoc />
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
}

/// <summary>
/// One recorded log entry.
/// </summary>
/// <param name="Level">The entry level.</param>
/// <param name="EventId">The event ID.</param>
/// <param name="Values">The structured values by name.</param>
/// <param name="Exception">The logged exception, or null.</param>
public record LogEntry(LogLevel Level, int EventId, IReadOnlyDictionary<string, object> Values, Exception? Exception);
