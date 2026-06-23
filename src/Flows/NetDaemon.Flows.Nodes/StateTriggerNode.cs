using System.Reactive.Linq;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Abstractions;
using NetDaemon.HassModel;
using NetDaemon.HassModel.Entities;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="StateTriggerNode"/>.</summary>
public sealed class StateTriggerConfig
{
    /// <summary>The entity to watch.</summary>
    [NodeConfigField(Label = "Entity", Control = NodeControl.EntityPicker, Required = true)]
    public string EntityId { get; init; } = "";

    /// <summary>Optional: only trigger when the new state equals this value.</summary>
    [NodeConfigField(Label = "To state", Description = "Only trigger when the new state matches")]
    public string? ToState { get; init; }

    /// <summary>Optional: only trigger when the old state equals this value.</summary>
    [NodeConfigField(Label = "From state", Description = "Only trigger when the old state matches")]
    public string? FromState { get; init; }
}

/// <summary>
/// Emits a message whenever a Home Assistant entity's state changes (optionally filtered by the
/// from/to state). The payload is the new state value.
/// </summary>
[FlowNode("ha.state-trigger",
    Category = "home-assistant",
    DisplayName = "State Trigger",
    Color = "#83c6ff",
    Icon = "bolt",
    Description = "Triggers when an entity state changes")]
[FlowNodeConfig(typeof(StateTriggerConfig))]
[OutputPort("out", Label = "Changed")]
public sealed class StateTriggerNode : IFlowSourceNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Produce(INodeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var ha = context.Services.GetRequiredService<IHaContext>();
        var config = context.GetConfig<StateTriggerConfig>();

        var stream = ha.Entity(config.EntityId).StateChanges()
            .Where(change => string.IsNullOrEmpty(config.ToState) || change.New?.State == config.ToState)
            .Where(change => string.IsNullOrEmpty(config.FromState) || change.Old?.State == config.FromState)
            .Select(change => new FlowMessage(
                payload: change.New?.State,
                topic: config.EntityId,
                meta: new Dictionary<string, object?>(StringComparer.Ordinal)
                {
                    ["entityId"] = config.EntityId,
                    ["oldState"] = change.Old?.State,
                    ["newState"] = change.New?.State
                }));

        return [stream];
    }
}
