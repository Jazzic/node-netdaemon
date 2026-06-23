using System.Reactive.Linq;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;
using NetDaemon.HassModel;
using NetDaemon.HassModel.Entities;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="CallServiceNode"/>.</summary>
public sealed class CallServiceConfig
{
    /// <summary>The service domain, for example <c>light</c>.</summary>
    [NodeConfigField(Label = "Domain", Required = true)]
    public string Domain { get; init; } = "";

    /// <summary>The service name, for example <c>turn_on</c>.</summary>
    [NodeConfigField(Label = "Service", Control = NodeControl.ServicePicker, Required = true)]
    public string Service { get; init; } = "";

    /// <summary>Optional target entity id.</summary>
    [NodeConfigField(Label = "Entity", Control = NodeControl.EntityPicker)]
    public string? EntityId { get; init; }

    /// <summary>Optional service data as a JSON object string.</summary>
    [NodeConfigField(Label = "Data (JSON)", Control = NodeControl.CodeEditor)]
    public string? DataJson { get; init; }
}

/// <summary>
/// Calls a Home Assistant service for every incoming message, then passes the message through so it
/// can drive downstream nodes.
/// </summary>
[FlowNode("ha.call-service",
    Category = "home-assistant",
    DisplayName = "Call Service",
    Color = "#7fd6a8",
    Icon = "play",
    Description = "Calls a Home Assistant service")]
[FlowNodeConfig(typeof(CallServiceConfig))]
[InputPort("in")]
[OutputPort("out")]
public sealed class CallServiceNode : IFlowNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(inputs);

        var ha = context.Services.GetRequiredService<IHaContext>();
        var config = context.GetConfig<CallServiceConfig>();
        var target = string.IsNullOrEmpty(config.EntityId) ? null : ServiceTarget.FromEntity(config.EntityId);
        var data = ParseData(config.DataJson);

        var stream = inputs[0].Select(message =>
        {
            try
            {
                ha.CallService(config.Domain, config.Service, target, data);
            }
            catch (Exception ex)
            {
                context.Logger.LogError(ex,
                    "Error calling service {Domain}.{Service}", config.Domain, config.Service);
            }
            return message;
        });

        return [stream];
    }

    private static object? ParseData(string? dataJson)
    {
        if (string.IsNullOrWhiteSpace(dataJson)) return null;
        try
        {
            return JsonSerializer.Deserialize<JsonElement>(dataJson);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
