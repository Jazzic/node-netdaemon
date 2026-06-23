namespace NetDaemon.Flows.Engine.Nodes;

/// <summary>
/// Contributes node descriptors that are computed at runtime rather than discovered via reflection,
/// for example nodes derived from the live Home Assistant entity/service catalog. Register
/// implementations in DI; the manifest generator merges them with the reflected nodes.
/// </summary>
public interface IDynamicNodeProvider
{
    /// <summary>Returns the dynamically generated node descriptors.</summary>
    IReadOnlyList<NodeDescriptor> GetNodes();
}
