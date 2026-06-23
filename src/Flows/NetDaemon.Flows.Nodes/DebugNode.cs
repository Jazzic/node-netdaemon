using System.Reactive.Linq;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="DebugNode"/>.</summary>
public sealed class DebugConfig
{
    /// <summary>An optional label shown with debug output.</summary>
    [NodeConfigField(Label = "Label")]
    public string? Label { get; init; }
}

/// <summary>
/// Logs each message and publishes a node status, mirroring Node-RED's debug node. Live message
/// streaming to the editor is layered on top of this in a later step. Passes the message through.
/// </summary>
[FlowNode("flow.debug",
    Category = "function",
    DisplayName = "Debug",
    Color = "#c7a3e7",
    Icon = "bug",
    Description = "Logs messages and reports node status")]
[FlowNodeConfig(typeof(DebugConfig))]
[InputPort("in")]
[OutputPort("out")]
public sealed class DebugNode : IFlowNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(inputs);

        var config = context.GetConfig<DebugConfig>();
        var label = string.IsNullOrEmpty(config.Label) ? "debug" : config.Label;

        var stream = inputs[0].Do(message =>
        {
            context.Logger.LogInformation("[{Label}] {Payload}", label, message.Payload);
            context.SetStatus(new NodeStatus("green", message.Payload?.ToString() ?? "null", "dot"));
        });

        return [stream];
    }
}
