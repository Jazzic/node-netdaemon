using System.Reactive.Linq;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Abstractions;
using NetDaemon.HassModel;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="EventTriggerNode"/>.</summary>
public sealed class EventTriggerConfig
{
    /// <summary>The Home Assistant event type to listen for.</summary>
    [NodeConfigField(Label = "Event type", Required = true)]
    public string EventType { get; init; } = "";
}

/// <summary>Emits a message whenever a matching Home Assistant event is fired.</summary>
[FlowNode("ha.event-trigger",
    Category = "home-assistant",
    DisplayName = "Event Trigger",
    Color = "#83c6ff",
    Icon = "bell",
    Description = "Triggers on a Home Assistant event")]
[FlowNodeConfig(typeof(EventTriggerConfig))]
[OutputPort("out", Label = "Event")]
public sealed class EventTriggerNode : IFlowSourceNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Produce(INodeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var ha = context.Services.GetRequiredService<IHaContext>();
        var config = context.GetConfig<EventTriggerConfig>();

        var stream = ha.Events
            .Where(e => e.EventType == config.EventType)
            .Select(e => new FlowMessage(payload: e.DataElement, topic: e.EventType));

        return [stream];
    }
}
