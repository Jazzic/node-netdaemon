using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Engine.Diagnostics;

namespace NetDaemon.Flows.Server.Diagnostics;

/// <summary>
/// An <see cref="ILoggerProvider"/> that captures log entries (Information and above) into the
/// <see cref="IFlowLogBuffer"/> so they can be backfilled and streamed to the editor.
/// </summary>
internal sealed class FlowLogLoggerProvider : ILoggerProvider
{
    private readonly IFlowLogBuffer _buffer;

    public FlowLogLoggerProvider(IFlowLogBuffer buffer)
    {
        _buffer = buffer;
    }

    public ILogger CreateLogger(string categoryName) => new FlowLogger(categoryName, _buffer);

    public void Dispose()
    {
    }

    private sealed class FlowLogger : ILogger
    {
        private readonly string _category;
        private readonly IFlowLogBuffer _buffer;

        public FlowLogger(string category, IFlowLogBuffer buffer)
        {
            _category = category;
            _buffer = buffer;
        }

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Information;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (!IsEnabled(logLevel)) return;
            var message = formatter(state, exception);
            if (exception is not null) message += " " + exception.Message;
            _buffer.Add(new FlowLogEntry(
                DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                logLevel.ToString(),
                _category,
                message));
        }
    }
}
