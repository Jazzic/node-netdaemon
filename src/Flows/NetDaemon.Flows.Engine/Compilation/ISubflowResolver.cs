using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>Resolves sub-flow definitions by id for expansion.</summary>
public interface ISubflowResolver
{
    /// <summary>Returns the sub-flow with the given id, or <c>null</c> if unknown.</summary>
    /// <param name="subflowId">The sub-flow id.</param>
    SubflowDefinition? Resolve(string subflowId);
}
