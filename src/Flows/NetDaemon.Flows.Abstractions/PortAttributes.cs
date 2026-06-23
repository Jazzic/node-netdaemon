namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// Declares an input port on a flow node. Apply once per input port. The declared order defines the
/// port index used when wiring nodes together. Declaring ports via attributes lets the editor render
/// a node without instantiating it.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class InputPortAttribute : Attribute
{
    /// <summary>Creates the attribute.</summary>
    /// <param name="id">The stable port id, unique within the node.</param>
    public InputPortAttribute(string id)
    {
        Id = id;
    }

    /// <summary>The stable port id, unique within the node.</summary>
    public string Id { get; }

    /// <summary>An optional human-readable label shown next to the port in the editor.</summary>
    public string? Label { get; init; }
}

/// <summary>
/// Declares an output port on a flow node. Apply once per output port. The declared order defines the
/// port index, which must match the order of observables returned from the node's build method.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = false)]
public sealed class OutputPortAttribute : Attribute
{
    /// <summary>Creates the attribute.</summary>
    /// <param name="id">The stable port id, unique within the node.</param>
    public OutputPortAttribute(string id)
    {
        Id = id;
    }

    /// <summary>The stable port id, unique within the node.</summary>
    public string Id { get; }

    /// <summary>An optional human-readable label shown next to the port in the editor.</summary>
    public string? Label { get; init; }
}
