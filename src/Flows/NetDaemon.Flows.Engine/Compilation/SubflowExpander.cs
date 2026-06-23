using System.Text.Json.Nodes;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Compilation;

/// <summary>
/// Flattens a flow that contains sub-flow instance nodes (<c>subflow:&lt;id&gt;</c>) into a plain
/// <see cref="FlowDefinition"/> the compiler can run. Each instance is inlined with its internal node
/// ids namespaced by the instance id, its parameters substituted, and its boundary wires reconnected
/// to the parent. Recursive sub-flow references are rejected.
/// </summary>
public static class SubflowExpander
{
    /// <summary>The node type prefix that marks a sub-flow instance.</summary>
    public const string SubflowTypePrefix = "subflow:";

    /// <summary>The reserved internal node id representing the sub-flow's external input ports.</summary>
    public const string InputEndpoint = "@in";

    /// <summary>The reserved internal node id representing the sub-flow's external output ports.</summary>
    public const string OutputEndpoint = "@out";

    /// <summary>Returns true if the flow contains any sub-flow instance nodes.</summary>
    /// <param name="flow">The flow.</param>
    public static bool HasSubflows(FlowDefinition flow) =>
        flow.Nodes.Exists(n => n.Type.StartsWith(SubflowTypePrefix, StringComparison.Ordinal));

    /// <summary>Expands all sub-flow instances in the flow into a flat flow definition.</summary>
    /// <param name="flow">The flow to expand.</param>
    /// <param name="resolver">Resolves referenced sub-flows.</param>
    /// <exception cref="FlowValidationException">On unknown or recursive sub-flow references, or invalid boundaries.</exception>
    public static FlowDefinition Expand(FlowDefinition flow, ISubflowResolver resolver)
    {
        ArgumentNullException.ThrowIfNull(flow);
        ArgumentNullException.ThrowIfNull(resolver);

        var result = new FlowDefinition
        {
            Id = flow.Id,
            Name = flow.Name,
            Enabled = flow.Enabled,
            SchemaVersion = flow.SchemaVersion,
            FlowVersion = flow.FlowVersion,
        };

        ExpandInto(flow.Nodes, flow.Wires, resolver, prefix: "",
            parameters: new Dictionary<string, string>(StringComparer.Ordinal),
            result, new HashSet<string>(StringComparer.Ordinal));

        return result;
    }

    private static void ExpandInto(
        IReadOnlyList<NodeInstance> nodes,
        IReadOnlyList<Wire> wires,
        ISubflowResolver resolver,
        string prefix,
        IReadOnlyDictionary<string, string> parameters,
        FlowDefinition result,
        HashSet<string> activeSubflows)
    {
        var instanceBoundaries = new Dictionary<string, Boundary>(StringComparer.Ordinal);
        var realNodeIds = new HashSet<string>(StringComparer.Ordinal);

        foreach (var node in nodes)
        {
            if (node.Type.StartsWith(SubflowTypePrefix, StringComparison.Ordinal))
            {
                instanceBoundaries[node.Id] = ExpandInstance(node, resolver, prefix, parameters, result, activeSubflows);
            }
            else
            {
                realNodeIds.Add(node.Id);
                result.Nodes.Add(new NodeInstance
                {
                    Id = prefix + node.Id,
                    Type = node.Type,
                    Name = node.Name,
                    Enabled = node.Enabled,
                    Config = Substitute(node.Config, parameters),
                    Position = node.Position,
                });
            }
        }

        foreach (var wire in wires)
        {
            if (wire.FromNode is InputEndpoint or OutputEndpoint || wire.ToNode is InputEndpoint or OutputEndpoint)
                continue; // boundary wires are resolved by the parent level

            foreach (var (fromNode, fromPort) in ResolveSource(wire, prefix, realNodeIds, instanceBoundaries))
            foreach (var (toNode, toPort) in ResolveTarget(wire, prefix, realNodeIds, instanceBoundaries))
            {
                result.Wires.Add(new Wire { FromNode = fromNode, FromPort = fromPort, ToNode = toNode, ToPort = toPort });
            }
        }
    }

    private static Boundary ExpandInstance(
        NodeInstance instanceNode,
        ISubflowResolver resolver,
        string prefix,
        IReadOnlyDictionary<string, string> parentParameters,
        FlowDefinition result,
        HashSet<string> activeSubflows)
    {
        var subflowId = instanceNode.Type[SubflowTypePrefix.Length..];
        var subflow = resolver.Resolve(subflowId)
            ?? throw new FlowValidationException([$"Unknown sub-flow '{subflowId}' referenced by node '{instanceNode.Id}'"]);

        if (!activeSubflows.Add(subflowId))
            throw new FlowValidationException([$"Recursive sub-flow reference detected: '{subflowId}'"]);

        var instancePrefix = prefix + instanceNode.Id + "/";
        var parameters = ResolveParameters(subflow, instanceNode);

        ValidateBoundaries(subflow);

        // Map each external port to the internal (namespaced, real) endpoints it connects to.
        var inputs = new Dictionary<string, List<Endpoint>>(StringComparer.Ordinal);
        var outputs = new Dictionary<string, List<Endpoint>>(StringComparer.Ordinal);
        foreach (var wire in subflow.Wires)
        {
            if (wire.FromNode == InputEndpoint)
                Add(inputs, wire.FromPort, new Endpoint(instancePrefix + wire.ToNode, wire.ToPort));
            else if (wire.ToNode == OutputEndpoint)
                Add(outputs, wire.ToPort, new Endpoint(instancePrefix + wire.FromNode, wire.FromPort));
        }

        ExpandInto(subflow.Nodes, subflow.Wires, resolver, instancePrefix, parameters, result, activeSubflows);

        activeSubflows.Remove(subflowId);
        return new Boundary(inputs, outputs);
    }

    private static IEnumerable<Endpoint> ResolveSource(
        Wire wire, string prefix, HashSet<string> realNodeIds, Dictionary<string, Boundary> boundaries)
    {
        if (realNodeIds.Contains(wire.FromNode))
            return [new Endpoint(prefix + wire.FromNode, wire.FromPort)];
        if (boundaries.TryGetValue(wire.FromNode, out var boundary))
            return boundary.Outputs.GetValueOrDefault(wire.FromPort) ?? [];
        return [];
    }

    private static IEnumerable<Endpoint> ResolveTarget(
        Wire wire, string prefix, HashSet<string> realNodeIds, Dictionary<string, Boundary> boundaries)
    {
        if (realNodeIds.Contains(wire.ToNode))
            return [new Endpoint(prefix + wire.ToNode, wire.ToPort)];
        if (boundaries.TryGetValue(wire.ToNode, out var boundary))
            return boundary.Inputs.GetValueOrDefault(wire.ToPort) ?? [];
        return [];
    }

    private static void ValidateBoundaries(SubflowDefinition subflow)
    {
        var realIds = subflow.Nodes
            .Where(n => !n.Type.StartsWith(SubflowTypePrefix, StringComparison.Ordinal))
            .Select(n => n.Id)
            .ToHashSet(StringComparer.Ordinal);

        foreach (var wire in subflow.Wires)
        {
            if (wire.FromNode == InputEndpoint && !realIds.Contains(wire.ToNode))
                throw new FlowValidationException(
                    [$"Sub-flow '{subflow.Id}': input boundary must connect to a real node, not '{wire.ToNode}'"]);
            if (wire.ToNode == OutputEndpoint && !realIds.Contains(wire.FromNode))
                throw new FlowValidationException(
                    [$"Sub-flow '{subflow.Id}': output boundary must connect from a real node, not '{wire.FromNode}'"]);
        }
    }

    private static Dictionary<string, string> ResolveParameters(SubflowDefinition subflow, NodeInstance instanceNode)
    {
        var parameters = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var param in subflow.Parameters)
            if (param.Default is not null)
                parameters[param.Name] = param.Default;

        if (instanceNode.Config is not null)
            foreach (var (key, value) in instanceNode.Config)
                if (value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out var str))
                    parameters[key] = str;

        return parameters;
    }

    private static JsonObject? Substitute(JsonObject? config, IReadOnlyDictionary<string, string> parameters)
    {
        if (config is null || parameters.Count == 0) return config?.DeepClone().AsObject();

        var clone = config.DeepClone().AsObject();
        foreach (var key in clone.Select(kvp => kvp.Key).ToList())
        {
            if (clone[key] is JsonValue value && value.TryGetValue<string>(out var str))
                clone[key] = SubstituteTokens(str, parameters);
        }
        return clone;
    }

    private static string SubstituteTokens(string input, IReadOnlyDictionary<string, string> parameters)
    {
        foreach (var (name, value) in parameters)
            input = input.Replace("${" + name + "}", value, StringComparison.Ordinal);
        return input;
    }

    private static void Add(Dictionary<string, List<Endpoint>> map, string key, Endpoint endpoint)
    {
        if (!map.TryGetValue(key, out var list))
        {
            list = [];
            map[key] = list;
        }
        list.Add(endpoint);
    }

    private readonly record struct Endpoint(string Node, string Port);

    private sealed record Boundary(
        Dictionary<string, List<Endpoint>> Inputs,
        Dictionary<string, List<Endpoint>> Outputs);
}
