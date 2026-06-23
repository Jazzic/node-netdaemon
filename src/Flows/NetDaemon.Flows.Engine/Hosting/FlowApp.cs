using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.AppModel;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Hosting;

/// <summary>
/// A deployed flow running as a first-class NetDaemon application. Built inside the per-application DI
/// scope created by the AppModel; the compiled reactive subscription tree is disposed when the app
/// (and thus the scope) is torn down.
/// </summary>
internal sealed class FlowApp : IAsyncInitializable, IAsyncDisposable
{
    private readonly FlowDefinition _flow;
    private readonly IFlowCompiler _compiler;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<FlowApp> _logger;
    private IDisposable? _running;

    public FlowApp(
        FlowDefinition flow,
        IFlowCompiler compiler,
        IServiceProvider serviceProvider,
        ILogger<FlowApp> logger)
    {
        _flow = flow;
        _compiler = compiler;
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    public Task InitializeAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting flow {FlowId} ({FlowName})", _flow.Id, _flow.Name);
        var diagnostics = _serviceProvider.GetService<IFlowDiagnostics>();
        Action<string, Abstractions.NodeStatus>? statusCallback = diagnostics is null
            ? null
            : (nodeId, status) => diagnostics.PublishStatus(new NodeStatusUpdate(_flow.Id, nodeId, status));
        _running = _compiler.Compile(_flow, _serviceProvider, statusCallback);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _running?.Dispose();
        _running = null;
        return ValueTask.CompletedTask;
    }
}
