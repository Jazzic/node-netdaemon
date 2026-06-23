using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Storage;

/// <summary>Persists sub-flow definitions and resolves them during compilation.</summary>
public interface ISubflowStore : ISubflowResolver
{
    /// <summary>Returns all stored sub-flows.</summary>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<IReadOnlyList<SubflowDefinition>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the sub-flow with the given id, or <c>null</c>.</summary>
    /// <param name="id">The sub-flow id.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<SubflowDefinition?> GetAsync(string id, CancellationToken cancellationToken = default);

    /// <summary>Creates or updates a sub-flow.</summary>
    /// <param name="subflow">The sub-flow.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task SaveAsync(SubflowDefinition subflow, CancellationToken cancellationToken = default);

    /// <summary>Deletes a sub-flow. Returns true if it existed.</summary>
    /// <param name="id">The sub-flow id.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default);
}
