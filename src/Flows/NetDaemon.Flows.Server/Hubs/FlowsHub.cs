using Microsoft.AspNetCore.SignalR;

namespace NetDaemon.Flows.Server.Hubs;

/// <summary>
/// Realtime channel between the editor and the engine: live debug/trace messages, per-node status and
/// log streaming. Clients join a group per open flow so only inspected flows incur tracing cost.
/// Message production is layered on in a later step; this hub provides the connection and grouping.
/// </summary>
public sealed class FlowsHub : Hub
{
    /// <summary>Subscribes the caller to updates for a specific flow.</summary>
    /// <param name="flowId">The flow id to watch.</param>
    public Task SubscribeToFlow(string flowId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, GroupFor(flowId));

    /// <summary>Unsubscribes the caller from updates for a specific flow.</summary>
    /// <param name="flowId">The flow id to stop watching.</param>
    public Task UnsubscribeFromFlow(string flowId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupFor(flowId));

    /// <summary>The SignalR group name for a flow.</summary>
    /// <param name="flowId">The flow id.</param>
    public static string GroupFor(string flowId) => $"flow:{flowId}";
}
