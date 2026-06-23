using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Engine.Nodes;

/// <summary>Describes an input or output port of a node for the editor.</summary>
/// <param name="Id">The port id.</param>
/// <param name="Label">An optional human-readable label.</param>
public sealed record PortDescriptor(string Id, string? Label);

/// <summary>Describes a single configuration field of a node for the editor's property panel.</summary>
/// <param name="Key">The config property name (the JSON key).</param>
/// <param name="Label">The human-readable label.</param>
/// <param name="Control">The editor control to render.</param>
/// <param name="Required">Whether the field is required.</param>
/// <param name="Description">Optional help text.</param>
/// <param name="Options">Options for a select control, if any.</param>
public sealed record ConfigFieldDescriptor(
    string Key,
    string Label,
    NodeControl Control,
    bool Required,
    string? Description,
    IReadOnlyList<string>? Options);

/// <summary>
/// The full description of a node type, emitted into the node manifest the editor consumes to render
/// the palette and property panels.
/// </summary>
public sealed record NodeDescriptor
{
    /// <summary>The stable node type id.</summary>
    public required string Type { get; init; }

    /// <summary>The palette category.</summary>
    public required string Category { get; init; }

    /// <summary>The human-readable display name.</summary>
    public required string DisplayName { get; init; }

    /// <summary>The node color (CSS color string).</summary>
    public required string Color { get; init; }

    /// <summary>An optional icon identifier.</summary>
    public string? Icon { get; init; }

    /// <summary>An optional description.</summary>
    public string? Description { get; init; }

    /// <summary>Whether this node is a source/trigger node (produces messages without inputs).</summary>
    public bool IsSource { get; init; }

    /// <summary>The declared input ports, in order.</summary>
    public IReadOnlyList<PortDescriptor> Inputs { get; init; } = [];

    /// <summary>The declared output ports, in order.</summary>
    public IReadOnlyList<PortDescriptor> Outputs { get; init; } = [];

    /// <summary>The configuration fields, if the node declared a config type.</summary>
    public IReadOnlyList<ConfigFieldDescriptor> Config { get; init; } = [];
}
