using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Hosting;

/// <summary>
/// An engine-owned runtime that can start, stop and <b>reload a single flow</b> without disturbing the
/// others — the fine-grained alternative to a full AppModel reload. Each flow runs in its own DI scope
/// so its subscriptions are torn down independently.
/// </summary>
public interface IFlowHost
{
    /// <summary>Starts (or restarts) a flow.</summary>
    /// <param name="flow">The flow to run.</param>
    void StartFlow(FlowDefinition flow);

    /// <summary>Rebuilds a single running flow in place, leaving all other flows untouched.</summary>
    /// <param name="flow">The flow to reload.</param>
    void ReloadFlow(FlowDefinition flow);

    /// <summary>Stops and disposes a running flow.</summary>
    /// <param name="flowId">The flow id.</param>
    void StopFlow(string flowId);

    /// <summary>The ids of currently running flows.</summary>
    IReadOnlyCollection<string> RunningFlowIds { get; }
}

/// <inheritdoc />
public sealed class FlowHost : IFlowHost, IAsyncDisposable
{
    private readonly IServiceProvider _rootProvider;
    private readonly IFlowCompiler _compiler;
    private readonly IFlowDiagnostics? _diagnostics;
    private readonly ILogger<FlowHost> _logger;
    private readonly ConcurrentDictionary<string, RunningFlow> _flows = new(StringComparer.Ordinal);

    private sealed record RunningFlow(IServiceScope Scope, IDisposable Subscription);

    /// <summary>Creates the host.</summary>
    public FlowHost(
        IServiceProvider rootProvider,
        IFlowCompiler compiler,
        ILogger<FlowHost> logger,
        IFlowDiagnostics? diagnostics = null)
    {
        _rootProvider = rootProvider;
        _compiler = compiler;
        _logger = logger;
        _diagnostics = diagnostics;
    }

    /// <inheritdoc />
    public IReadOnlyCollection<string> RunningFlowIds => _flows.Keys.ToList();

    /// <inheritdoc />
    public void StartFlow(FlowDefinition flow)
    {
        ArgumentNullException.ThrowIfNull(flow);
        StopFlow(flow.Id);

        var scope = _rootProvider.CreateScope();
        Action<string, NodeStatus>? statusCallback = _diagnostics is null
            ? null
            : (nodeId, status) => _diagnostics.PublishStatus(new NodeStatusUpdate(flow.Id, nodeId, status));

        var subscription = _compiler.Compile(flow, scope.ServiceProvider, statusCallback);
        _flows[flow.Id] = new RunningFlow(scope, subscription);
        _logger.LogInformation("Flow {FlowId} started in flow host", flow.Id);
    }

    /// <inheritdoc />
    public void ReloadFlow(FlowDefinition flow) => StartFlow(flow);

    /// <inheritdoc />
    public void StopFlow(string flowId)
    {
        if (_flows.TryRemove(flowId, out var running))
        {
            running.Subscription.Dispose();
            running.Scope.Dispose();
            _logger.LogInformation("Flow {FlowId} stopped in flow host", flowId);
        }
    }

    /// <summary>Stops all running flows.</summary>
    public async ValueTask DisposeAsync()
    {
        foreach (var id in _flows.Keys.ToList())
            StopFlow(id);
        await ValueTask.CompletedTask;
    }
}
