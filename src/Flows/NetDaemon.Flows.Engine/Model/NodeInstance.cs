using System.Text.Json.Nodes;

namespace NetDaemon.Flows.Engine.Model;

/// <summary>
/// A single placed node within a <see cref="FlowDefinition"/>.
/// </summary>
public sealed class NodeInstance
{
    /// <summary>The unique id of this node instance within the flow.</summary>
    public string Id { get; set; } = "";

    /// <summary>
    /// The node type id, matching a <see cref="Abstractions.FlowNodeAttribute.Type"/> of a registered
    /// node (or a <c>"subflow:&lt;id&gt;"</c> reference).
    /// </summary>
    public string Type { get; set; } = "";

    /// <summary>An optional display name override shown in the editor.</summary>
    public string? Name { get; set; }

    /// <summary>Whether this node is enabled. Disabled nodes are bypassed when the flow is compiled.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// The node's configuration as stored by the editor. Bound to the node's strongly-typed config POCO
    /// at build time via <see cref="Abstractions.INodeContext.GetConfig{TConfig}"/>.
    /// </summary>
    public JsonObject? Config { get; init; }

    /// <summary>The node's position on the editor canvas. Ignored by the engine.</summary>
    public NodePosition? Position { get; init; }
}

/// <summary>The position of a node on the editor canvas.</summary>
/// <param name="X">The x coordinate.</param>
/// <param name="Y">The y coordinate.</param>
public sealed record NodePosition(double X, double Y);
