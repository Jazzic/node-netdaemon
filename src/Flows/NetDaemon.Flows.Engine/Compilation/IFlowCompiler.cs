using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>
/// Compiles a <see cref="FlowDefinition"/> into a live tree of reactive subscriptions over Home
/// Assistant. Compilation performs no dynamic assembly loading: nodes are wired together as
/// observables, so deploying/undeploying is just building and disposing the returned subscription.
/// </summary>
public interface IFlowCompiler
{
    /// <summary>
    /// Validates the flow and returns a list of error messages. An empty list means the flow is valid.
    /// </summary>
    /// <param name="flow">The flow to validate.</param>
    IReadOnlyList<string> Validate(FlowDefinition flow);

    /// <summary>
    /// Validates and compiles the flow, subscribing all node pipelines.
    /// </summary>
    /// <param name="flow">The flow to compile.</param>
    /// <param name="serviceProvider">The (per-application scoped) service provider used to resolve node dependencies.</param>
    /// <param name="statusCallback">An optional callback invoked when a node publishes a status.</param>
    /// <returns>A disposable that tears down the whole flow when disposed.</returns>
    /// <exception cref="FlowValidationException">Thrown when the flow is invalid.</exception>
    IDisposable Compile(
        FlowDefinition flow,
        IServiceProvider serviceProvider,
        Action<string, NodeStatus>? statusCallback = null);
}
