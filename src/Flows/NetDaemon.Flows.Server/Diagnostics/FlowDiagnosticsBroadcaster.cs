using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Hosting;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Server.Hubs;

namespace NetDaemon.Flows.Server.Diagnostics;

/// <summary>
/// Bridges the in-process diagnostics bus and log buffer to the editor over SignalR: node traces and
/// statuses go to the per-flow group; log entries are broadcast to all clients.
/// </summary>
internal sealed class FlowDiagnosticsBroadcaster : IHostedService
{
    private readonly IHubContext<FlowsHub> _hub;
    private readonly IFlowDiagnostics _diagnostics;
    private readonly IFlowLogBuffer _logs;
    private readonly List<IDisposable> _subscriptions = [];

    public FlowDiagnosticsBroadcaster(
        IHubContext<FlowsHub> hub,
        IFlowDiagnostics diagnostics,
        IFlowLogBuffer logs)
    {
        _hub = hub;
        _diagnostics = diagnostics;
        _logs = logs;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _subscriptions.Add(_diagnostics.Traces.Subscribe(trace =>
            _ = _hub.Clients.Group(FlowsHub.GroupFor(trace.FlowId)).SendAsync("trace", trace, CancellationToken.None)));

        _subscriptions.Add(_diagnostics.Statuses.Subscribe(status =>
            _ = _hub.Clients.Group(FlowsHub.GroupFor(status.FlowId)).SendAsync("status", status, CancellationToken.None)));

        _subscriptions.Add(_logs.Stream.Subscribe(entry =>
            _ = _hub.Clients.All.SendAsync("log", entry, CancellationToken.None)));

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var subscription in _subscriptions)
            subscription.Dispose();
        _subscriptions.Clear();
        return Task.CompletedTask;
    }
}
