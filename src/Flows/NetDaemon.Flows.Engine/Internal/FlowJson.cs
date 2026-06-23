using System.Text.Json;
using System.Text.Json.Serialization;

namespace NetDaemon.Flows.Engine.Internal;

/// <summary>
/// Shared <see cref="JsonSerializerOptions"/> used for flow definitions, node configuration and the
/// node manifest, so persistence and the editor agree on casing and enum representation.
/// </summary>
public static class FlowJson
{
    /// <summary>The shared serializer options (camelCase, string enums, case-insensitive reads).</summary>
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = true
        };
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
