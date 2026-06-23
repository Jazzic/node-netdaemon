using System.Reactive.Linq;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="SwitchNode"/>.</summary>
public sealed class SwitchConfig
{
    /// <summary>Messages whose payload string equals this value are routed to the matched output.</summary>
    [NodeConfigField(Label = "Equals")]
    public string? EqualsValue { get; init; }
}

/// <summary>
/// Routes a message to the <c>matched</c> output when its payload (as a string) equals the configured
/// value, otherwise to the <c>unmatched</c> output.
/// </summary>
[FlowNode("flow.switch",
    Category = "function",
    DisplayName = "Switch",
    Color = "#e7d2a3",
    Icon = "git-branch",
    Description = "Routes messages by payload value")]
[FlowNodeConfig(typeof(SwitchConfig))]
[InputPort("in")]
[OutputPort("matched", Label = "Matched")]
[OutputPort("unmatched", Label = "Unmatched")]
public sealed class SwitchNode : IFlowNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(inputs);

        var config = context.GetConfig<SwitchConfig>();
        var input = inputs[0];

        bool Matches(FlowMessage message) =>
            string.Equals(message.PayloadAs<string>() ?? message.Payload?.ToString(),
                config.EqualsValue, StringComparison.Ordinal);

        var matched = input.Where(Matches);
        var unmatched = input.Where(message => !Matches(message));

        // Order must match the declared output ports: matched, unmatched.
        return [matched, unmatched];
    }
}
