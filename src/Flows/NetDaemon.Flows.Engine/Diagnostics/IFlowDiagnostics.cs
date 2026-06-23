using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Engine.Diagnostics;

/// <summary>A message observed on a node output port (a Node-RED style debug/trace event).</summary>
/// <param name="FlowId">The flow id.</param>
/// <param name="NodeId">The node id that emitted the message.</param>
/// <param name="Port">The output port id.</param>
/// <param name="Payload">A string rendering of the payload.</param>
/// <param name="Topic">The message topic, if any.</param>
public sealed record NodeTrace(string FlowId, string NodeId, string Port, string? Payload, string? Topic);

/// <summary>A status update published by a node.</summary>
/// <param name="FlowId">The flow id.</param>
/// <param name="NodeId">The node id.</param>
/// <param name="Status">The status.</param>
public sealed record NodeStatusUpdate(string FlowId, string NodeId, NodeStatus Status);

/// <summary>
/// In-process bus for live flow diagnostics: per-node message traces and status updates. The server
/// bridges these to the editor over SignalR. Tracing is opt-in per node to bound overhead.
/// </summary>
public interface IFlowDiagnostics
{
    /// <summary>The stream of node traces (only emitted for nodes with tracing enabled).</summary>
    IObservable<NodeTrace> Traces { get; }

    /// <summary>The stream of node status updates.</summary>
    IObservable<NodeStatusUpdate> Statuses { get; }

    /// <summary>Publishes a node trace.</summary>
    /// <param name="trace">The trace.</param>
    void PublishTrace(NodeTrace trace);

    /// <summary>Publishes a node status update.</summary>
    /// <param name="status">The status.</param>
    void PublishStatus(NodeStatusUpdate status);

    /// <summary>Whether tracing is enabled for the given node.</summary>
    /// <param name="flowId">The flow id.</param>
    /// <param name="nodeId">The node id.</param>
    bool IsTraced(string flowId, string nodeId);

    /// <summary>Enables or disables tracing for the given node.</summary>
    /// <param name="flowId">The flow id.</param>
    /// <param name="nodeId">The node id.</param>
    /// <param name="traced">Whether to trace.</param>
    void SetTraced(string flowId, string nodeId, bool traced);
}
