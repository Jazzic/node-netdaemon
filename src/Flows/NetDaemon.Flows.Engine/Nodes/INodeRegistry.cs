namespace NetDaemon.Flows.Engine.Nodes;

/// <summary>
/// Resolves registered flow node types and exposes their descriptors for the node manifest.
/// </summary>
public interface INodeRegistry
{
    /// <summary>All registered node descriptors.</summary>
    IReadOnlyList<NodeDescriptor> Descriptors { get; }

    /// <summary>Resolves the CLR type implementing the given node type id, or <c>null</c> if unknown.</summary>
    /// <param name="typeId">The node type id (<see cref="Abstractions.FlowNodeAttribute.Type"/>).</param>
    Type? ResolveNodeType(string typeId);

    /// <summary>Gets the descriptor for the given node type id, or <c>null</c> if unknown.</summary>
    /// <param name="typeId">The node type id.</param>
    NodeDescriptor? GetDescriptor(string typeId);
}
