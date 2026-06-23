namespace NetDaemon.Flows.Engine.Model;

/// <summary>
/// The persisted definition of a flow: a set of nodes and the wires connecting them. This is the
/// document the editor reads/writes and the engine compiles.
/// </summary>
public sealed class FlowDefinition
{
    /// <summary>The current persistence schema version emitted by this build.</summary>
    public const int CurrentSchemaVersion = 1;

    /// <summary>The unique id of the flow.</summary>
    public string Id { get; set; } = "";

    /// <summary>A human-readable name for the flow.</summary>
    public string Name { get; set; } = "";

    /// <summary>Whether the flow should be deployed and run.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>The schema version of this document, used for migration on load.</summary>
    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    /// <summary>A monotonically increasing version of the flow's content, bumped on each save.</summary>
    public int FlowVersion { get; set; } = 1;

    /// <summary>The nodes in the flow.</summary>
    public List<NodeInstance> Nodes { get; init; } = [];

    /// <summary>The wires connecting node output ports to node input ports.</summary>
    public List<Wire> Wires { get; init; } = [];
}
