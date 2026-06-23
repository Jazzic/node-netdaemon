using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Engine.Nodes;

/// <summary>
/// Produces the node manifest the editor consumes: the reflected <see cref="FlowNodeAttribute"/> nodes
/// from the <see cref="INodeRegistry"/> merged with any runtime-generated nodes from
/// <see cref="IDynamicNodeProvider"/> implementations.
/// </summary>
public sealed class NodeManifestGenerator
{
    private readonly INodeRegistry _registry;
    private readonly IEnumerable<IDynamicNodeProvider> _dynamicProviders;

    /// <summary>Creates the generator.</summary>
    /// <param name="registry">The reflected node registry.</param>
    /// <param name="dynamicProviders">Registered dynamic node providers.</param>
    public NodeManifestGenerator(INodeRegistry registry, IEnumerable<IDynamicNodeProvider> dynamicProviders)
    {
        _registry = registry;
        _dynamicProviders = dynamicProviders;
    }

    /// <summary>Returns the full set of node descriptors for the palette.</summary>
    public IReadOnlyList<NodeDescriptor> GetManifest()
    {
        var nodes = new List<NodeDescriptor>(_registry.Descriptors);
        foreach (var provider in _dynamicProviders)
            nodes.AddRange(provider.GetNodes());
        return nodes;
    }
}
