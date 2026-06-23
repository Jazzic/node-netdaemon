namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// Associates a node with its strongly-typed configuration POCO so the engine can emit the node's
/// configuration field schema (from <see cref="NodeConfigFieldAttribute"/>) into the node manifest.
/// Apply to a node class; the referenced type's properties describe the editor's property panel.
/// </summary>
[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public sealed class FlowNodeConfigAttribute : Attribute
{
    /// <summary>Creates the attribute.</summary>
    /// <param name="configType">The configuration POCO type for the node.</param>
    public FlowNodeConfigAttribute(Type configType)
    {
        ConfigType = configType;
    }

    /// <summary>The configuration POCO type for the node.</summary>
    public Type ConfigType { get; }
}
