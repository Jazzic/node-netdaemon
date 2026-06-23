using Microsoft.Extensions.Logging;

namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// The services and metadata available to a node when it builds its reactive behavior. A fresh
/// context is supplied per node instance when a flow is deployed.
/// </summary>
public interface INodeContext
{
    /// <summary>
    /// The per-application scoped service provider. Resolve Home Assistant services such as
    /// <c>IHaContext</c> or the scheduler from here so this abstractions package stays dependency-free.
    /// </summary>
    IServiceProvider Services { get; }

    /// <summary>A logger scoped to this node.</summary>
    ILogger Logger { get; }

    /// <summary>The id of the flow this node belongs to.</summary>
    string FlowId { get; }

    /// <summary>
    /// The id of this node instance within the flow. For nodes inside a sub-flow instance this is
    /// namespaced with the instance id.
    /// </summary>
    string NodeId { get; }

    /// <summary>
    /// Binds the node's stored configuration to a strongly-typed POCO. Returns a new instance with
    /// defaults when the node has no stored configuration.
    /// </summary>
    /// <typeparam name="TConfig">The configuration type.</typeparam>
    TConfig GetConfig<TConfig>() where TConfig : class, new();

    /// <summary>
    /// Publishes a status indicator for this node to the editor.
    /// </summary>
    /// <param name="status">The status to publish.</param>
    void SetStatus(NodeStatus status);
}
