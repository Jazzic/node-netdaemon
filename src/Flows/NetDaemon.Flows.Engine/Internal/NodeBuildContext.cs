using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Engine.Internal;

/// <summary>
/// The concrete <see cref="INodeContext"/> supplied to a node when a flow is compiled.
/// </summary>
internal sealed class NodeBuildContext : INodeContext
{
    private readonly JsonObject? _config;
    private readonly Action<string, NodeStatus>? _statusCallback;

    public NodeBuildContext(
        IServiceProvider services,
        ILogger logger,
        string flowId,
        string nodeId,
        JsonObject? config,
        Action<string, NodeStatus>? statusCallback)
    {
        Services = services;
        Logger = logger;
        FlowId = flowId;
        NodeId = nodeId;
        _config = config;
        _statusCallback = statusCallback;
    }

    public IServiceProvider Services { get; }

    public ILogger Logger { get; }

    public string FlowId { get; }

    public string NodeId { get; }

    public TConfig GetConfig<TConfig>() where TConfig : class, new()
    {
        if (_config is null) return new TConfig();
        return _config.Deserialize<TConfig>(FlowJson.Options) ?? new TConfig();
    }

    public void SetStatus(NodeStatus status) => _statusCallback?.Invoke(NodeId, status);
}
