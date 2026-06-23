using System.Reactive.Linq;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="ChangeNode"/>.</summary>
public sealed class ChangeConfig
{
    /// <summary>When set, replaces the message payload with this value.</summary>
    [NodeConfigField(Label = "Set payload")]
    public string? SetPayload { get; init; }

    /// <summary>When set, replaces the message topic with this value.</summary>
    [NodeConfigField(Label = "Set topic")]
    public string? SetTopic { get; init; }
}

/// <summary>Sets the payload and/or topic of each message passing through.</summary>
[FlowNode("flow.change",
    Category = "function",
    DisplayName = "Change",
    Color = "#e7d2a3",
    Icon = "edit",
    Description = "Sets the payload and/or topic")]
[FlowNodeConfig(typeof(ChangeConfig))]
[InputPort("in")]
[OutputPort("out")]
public sealed class ChangeNode : IFlowNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(inputs);

        var config = context.GetConfig<ChangeConfig>();

        var stream = inputs[0].Select(message => message with
        {
            Payload = config.SetPayload ?? message.Payload,
            Topic = config.SetTopic ?? message.Topic
        });

        return [stream];
    }
}
