using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Internal;

namespace NetDaemon.Flows.Tests.Nodes;

/// <summary>A simple <see cref="INodeContext"/> for unit-testing individual nodes in isolation.</summary>
internal sealed class TestNodeContext : INodeContext
{
    private readonly JsonObject? _config;

    public TestNodeContext(IServiceProvider services, JsonObject? config = null)
    {
        Services = services;
        _config = config;
    }

    public IServiceProvider Services { get; }

    public ILogger Logger { get; } = NullLogger.Instance;

    public string FlowId => "test-flow";

    public string NodeId => "test-node";

    public List<NodeStatus> Statuses { get; } = [];

    public TConfig GetConfig<TConfig>() where TConfig : class, new() =>
        _config?.Deserialize<TConfig>(FlowJson.Options) ?? new TConfig();

    public void SetStatus(NodeStatus status) => Statuses.Add(status);
}
