using System.Reflection;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Engine.Nodes;

/// <summary>
/// Discovers <see cref="FlowNodeAttribute"/>-decorated node types via reflection and builds their
/// descriptors. Mirrors how the AppModel discovers <c>[NetDaemonApp]</c> types.
/// </summary>
public sealed class NodeRegistry : INodeRegistry
{
    private readonly Dictionary<string, Type> _typesById = new(StringComparer.Ordinal);
    private readonly Dictionary<string, NodeDescriptor> _descriptorsById = new(StringComparer.Ordinal);

    /// <summary>Creates a registry scanning the supplied assemblies for node types.</summary>
    /// <param name="assemblies">The assemblies to scan.</param>
    public NodeRegistry(IEnumerable<Assembly> assemblies)
    {
        ArgumentNullException.ThrowIfNull(assemblies);

        foreach (var type in assemblies.SelectMany(GetLoadableTypes).Where(IsFlowNodeType))
        {
            var attr = type.GetCustomAttribute<FlowNodeAttribute>()!;
            if (_typesById.ContainsKey(attr.Type))
                throw new InvalidOperationException(
                    $"Duplicate flow node type id '{attr.Type}' on {type.FullName} and {_typesById[attr.Type].FullName}");

            _typesById[attr.Type] = type;
            _descriptorsById[attr.Type] = BuildDescriptor(type, attr);
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<NodeDescriptor> Descriptors => _descriptorsById.Values.ToList();

    /// <inheritdoc />
    public Type? ResolveNodeType(string typeId) => _typesById.GetValueOrDefault(typeId);

    /// <inheritdoc />
    public NodeDescriptor? GetDescriptor(string typeId) => _descriptorsById.GetValueOrDefault(typeId);

    private static bool IsFlowNodeType(Type type) =>
        type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
        && type.GetCustomAttribute<FlowNodeAttribute>() is not null
        && (typeof(IFlowNode).IsAssignableFrom(type) || typeof(IFlowSourceNode).IsAssignableFrom(type));

    private static IEnumerable<Type> GetLoadableTypes(Assembly assembly)
    {
        try
        {
            return assembly.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.Where(t => t is not null)!;
        }
    }

    private static NodeDescriptor BuildDescriptor(Type type, FlowNodeAttribute attr)
    {
        var inputs = type.GetCustomAttributes<InputPortAttribute>()
            .Select(p => new PortDescriptor(p.Id, p.Label)).ToList();
        var outputs = type.GetCustomAttributes<OutputPortAttribute>()
            .Select(p => new PortDescriptor(p.Id, p.Label)).ToList();

        var configFields = BuildConfigFields(type.GetCustomAttribute<FlowNodeConfigAttribute>()?.ConfigType);

        return new NodeDescriptor
        {
            Type = attr.Type,
            Category = attr.Category,
            DisplayName = attr.DisplayName ?? attr.Type,
            Color = attr.Color,
            Icon = attr.Icon,
            Description = attr.Description,
            IsSource = typeof(IFlowSourceNode).IsAssignableFrom(type),
            Inputs = inputs,
            Outputs = outputs,
            Config = configFields
        };
    }

    private static List<ConfigFieldDescriptor> BuildConfigFields(Type? configType)
    {
        if (configType is null) return [];

        return configType
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => (Property: p, Field: p.GetCustomAttribute<NodeConfigFieldAttribute>()))
            .Where(x => x.Field is not null)
            .Select(x => new ConfigFieldDescriptor(
                Key: x.Property.Name,
                Label: x.Field!.Label ?? x.Property.Name,
                Control: x.Field.Control,
                Required: x.Field.Required,
                Description: x.Field.Description,
                Options: x.Field.Options))
            .ToList();
    }
}
