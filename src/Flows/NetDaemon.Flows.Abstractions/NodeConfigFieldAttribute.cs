namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// The kind of editor control the GUI should render for a node configuration field. The engine emits
/// this in the node manifest so the editor can build a property panel generically.
/// </summary>
public enum NodeControl
{
    /// <summary>A single-line text input.</summary>
    Text,

    /// <summary>A multi-line text area.</summary>
    TextArea,

    /// <summary>A numeric input.</summary>
    Number,

    /// <summary>A boolean toggle/checkbox.</summary>
    Toggle,

    /// <summary>A dropdown populated from <see cref="NodeConfigFieldAttribute.Options"/>.</summary>
    Select,

    /// <summary>A Home Assistant entity picker (populated from the registry).</summary>
    EntityPicker,

    /// <summary>A Home Assistant service picker (populated from the service catalog).</summary>
    ServicePicker,

    /// <summary>A code editor (for example for inline C# function nodes or JSON).</summary>
    CodeEditor
}

/// <summary>
/// Describes a single configuration field of a node so the editor can render an input for it. Apply
/// to properties of a node's strongly-typed config POCO.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class NodeConfigFieldAttribute : Attribute
{
    /// <summary>The human-readable label shown for the field. Defaults to the property name.</summary>
    public string? Label { get; init; }

    /// <summary>The editor control to render. Defaults to <see cref="NodeControl.Text"/>.</summary>
    public NodeControl Control { get; init; } = NodeControl.Text;

    /// <summary>Whether the field must be provided before the flow can be deployed.</summary>
    public bool Required { get; init; }

    /// <summary>An optional help text / placeholder shown in the editor.</summary>
    public string? Description { get; init; }

    /// <summary>
    /// The selectable options for a <see cref="NodeControl.Select"/> control. Ignored for other controls.
    /// </summary>
    public string[]? Options { get; init; }
}
