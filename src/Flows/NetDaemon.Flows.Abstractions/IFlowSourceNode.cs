namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// A flow node that produces messages from an external source (a trigger) rather than transforming
/// inputs. Examples: a Home Assistant state-change trigger, a timer/inject node, an event trigger.
/// </summary>
/// <remarks>
/// A node may implement both <see cref="IFlowSourceNode"/> and <see cref="IFlowNode"/> if it both
/// produces messages and reacts to inputs, but most trigger nodes implement only this interface.
/// </remarks>
public interface IFlowSourceNode
{
    /// <summary>
    /// Produces this node's output streams.
    /// </summary>
    /// <param name="context">The node context (services, config, logging, status).</param>
    /// <returns>
    /// One observable per declared <see cref="OutputPortAttribute"/>, in declaration order.
    /// </returns>
    IReadOnlyList<IObservable<FlowMessage>> Produce(INodeContext context);
}
