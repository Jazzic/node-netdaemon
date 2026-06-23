using System.Reactive.Subjects;

namespace NetDaemon.Flows.Engine.Diagnostics;

/// <summary>A captured log entry, for streaming/backfilling logs to the editor.</summary>
/// <param name="Timestamp">When the entry was logged (unix ms).</param>
/// <param name="Level">The log level name.</param>
/// <param name="Category">The logger category.</param>
/// <param name="Message">The rendered message.</param>
public sealed record FlowLogEntry(long Timestamp, string Level, string Category, string Message);

/// <summary>
/// A bounded in-memory ring buffer of recent log entries plus a live stream, so the editor can backfill
/// recent logs on connect and then receive new ones in real time.
/// </summary>
public interface IFlowLogBuffer
{
    /// <summary>Adds an entry, evicting the oldest when the buffer is full.</summary>
    /// <param name="entry">The entry.</param>
    void Add(FlowLogEntry entry);

    /// <summary>Returns up to <paramref name="max"/> most recent entries (oldest first).</summary>
    /// <param name="max">The maximum number to return.</param>
    IReadOnlyList<FlowLogEntry> Recent(int max = 500);

    /// <summary>The live stream of new entries.</summary>
    IObservable<FlowLogEntry> Stream { get; }
}

/// <inheritdoc />
public sealed class FlowLogBuffer : IFlowLogBuffer, IDisposable
{
    private readonly int _capacity;
    private readonly LinkedList<FlowLogEntry> _entries = new();
    private readonly Lock _gate = new();
    private readonly Subject<FlowLogEntry> _stream = new();

    /// <summary>Creates the buffer.</summary>
    /// <param name="capacity">The maximum number of entries retained.</param>
    public FlowLogBuffer(int capacity = 5000)
    {
        _capacity = capacity;
    }

    /// <inheritdoc />
    public IObservable<FlowLogEntry> Stream => _stream;

    /// <inheritdoc />
    public void Add(FlowLogEntry entry)
    {
        lock (_gate)
        {
            _entries.AddLast(entry);
            while (_entries.Count > _capacity)
                _entries.RemoveFirst();
        }
        _stream.OnNext(entry);
    }

    /// <inheritdoc />
    public IReadOnlyList<FlowLogEntry> Recent(int max = 500)
    {
        lock (_gate)
        {
            return _entries.Reverse().Take(max).Reverse().ToList();
        }
    }

    /// <summary>Disposes the stream.</summary>
    public void Dispose() => _stream.Dispose();
}
