namespace NetDaemon.Flows.Engine.Model;

/// <summary>An external port of a sub-flow.</summary>
/// <param name="Id">The port id.</param>
/// <param name="Label">An optional label.</param>
public sealed record SubflowPort(string Id, string? Label = null);

/// <summary>A parameter of a sub-flow, substitutable into internal node config as <c>${Name}</c>.</summary>
/// <param name="Name">The parameter name.</param>
/// <param name="Default">An optional default value.</param>
public sealed record SubflowParameter(string Name, string? Default = null);

/// <summary>
/// A reusable sub-flow: a flow fragment with declared input/output ports and parameters that can be
/// placed as a single node (<c>subflow:&lt;id&gt;</c>) inside other flows. Inside the fragment, the
/// reserved endpoints <c>@in</c> and <c>@out</c> represent the external ports.
/// </summary>
public sealed class SubflowDefinition
{
    /// <summary>The unique id of the sub-flow.</summary>
    public string Id { get; set; } = "";

    /// <summary>A human-readable name.</summary>
    public string Name { get; set; } = "";

    /// <summary>The schema version of this document.</summary>
    public int SchemaVersion { get; set; } = 1;

    /// <summary>The declared input ports.</summary>
    public List<SubflowPort> Inputs { get; init; } = [];

    /// <summary>The declared output ports.</summary>
    public List<SubflowPort> Outputs { get; init; } = [];

    /// <summary>The declared parameters.</summary>
    public List<SubflowParameter> Parameters { get; init; } = [];

    /// <summary>The internal nodes.</summary>
    public List<NodeInstance> Nodes { get; init; } = [];

    /// <summary>
    /// The internal wires. Wires from <c>@in</c> connect an external input port to an internal node;
    /// wires to <c>@out</c> connect an internal node to an external output port.
    /// </summary>
    public List<Wire> Wires { get; init; } = [];
}
