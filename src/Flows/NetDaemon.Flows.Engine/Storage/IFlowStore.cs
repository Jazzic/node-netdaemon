using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Storage;

/// <summary>
/// Persists <see cref="FlowDefinition"/> documents. The default implementation stores one JSON file
/// per flow under the NetDaemon configuration folder.
/// </summary>
public interface IFlowStore
{
    /// <summary>Returns all stored flows.</summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<IReadOnlyList<FlowDefinition>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the flow with the given id, or <c>null</c> if it does not exist.</summary>
    /// <param name="id">The flow id.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<FlowDefinition?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a flow.</summary>
    /// <param name="flow">The flow to persist.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task SaveAsync(FlowDefinition flow, CancellationToken cancellationToken = default);

    /// <summary>Deletes a flow. Returns <c>true</c> if it existed.</summary>
    /// <param name="id">The flow id.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
