namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// Marks a class as a reusable flow node and supplies the metadata the editor uses to render it in
/// the palette. Discovered by the engine via reflection (analogous to <c>[NetDaemonApp]</c>).
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class FlowNodeAttribute : Attribute
{
    /// <summary>
    /// Creates the attribute.
    /// </summary>
    /// <param name="type">
    /// The stable, unique node type id (for example <c>"ha.state-trigger"</c>). This is persisted in
    /// flow definitions, so it must remain stable across versions.
    /// </param>
    public FlowNodeAttribute(string type)
    {
        Type = type;
    }

    /// <summary>The stable, unique node type id (for example <c>"ha.state-trigger"</c>).</summary>
    public string Type { get; }

    /// <summary>The palette category used to group the node in the editor.</summary>
    public string Category { get; init; } = "general";

    /// <summary>The human-readable name shown on the node. Defaults to <see cref="Type"/> when unset.</summary>
    public string? DisplayName { get; init; }

    /// <summary>The node color (CSS color string) used in the editor.</summary>
    public string Color { get; init; } = "#a6bbcf";

    /// <summary>An optional icon identifier used by the editor.</summary>
    public string? Icon { get; init; }

    /// <summary>An optional one-line description shown in the palette/help.</summary>
    public string? Description { get; init; }
}
