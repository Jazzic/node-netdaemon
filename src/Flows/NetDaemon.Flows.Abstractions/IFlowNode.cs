namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// A reusable flow node that transforms one or more input message streams into one or more output
/// message streams. Implemented by processing/action nodes. Source/trigger nodes implement
/// <see cref="IFlowSourceNode"/> instead.
/// </summary>
/// <remarks>
/// The engine calls <see cref="Build"/> once when a flow is deployed. The node wires up its reactive
/// behavior by composing the supplied input observables and returning one observable per declared
/// <see cref="OutputPortAttribute"/>. The returned observables are subscribed by the engine and
/// disposed together when the flow is undeployed.
/// </remarks>
public interface IFlowNode
{
    /// <summary>
    /// Builds the node's reactive behavior.
    /// </summary>
    /// <param name="context">The node context (services, config, logging, status).</param>
    /// <param name="inputs">
    /// One observable per declared <see cref="InputPortAttribute"/>, in declaration order. Each is the
    /// merged stream of all wires connected to that input port.
    /// </param>
    /// <returns>
    /// One observable per declared <see cref="OutputPortAttribute"/>, in declaration order.
    /// </returns>
    IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs);
}
