using System.Reactive.Concurrency;
using System.Reactive.Linq;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="DelayNode"/>.</summary>
public sealed class DelayConfig
{
    /// <summary>The delay applied to each message, in seconds.</summary>
    [NodeConfigField(Label = "Seconds", Control = NodeControl.Number)]
    public double Seconds { get; init; } = 1;
}

/// <summary>Delays each message by a configurable amount of time.</summary>
[FlowNode("flow.delay",
    Category = "function",
    DisplayName = "Delay",
    Color = "#e7d2a3",
    Icon = "clock",
    Description = "Delays messages")]
[FlowNodeConfig(typeof(DelayConfig))]
[InputPort("in")]
[OutputPort("out")]
public sealed class DelayNode : IFlowNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(inputs);

        var config = context.GetConfig<DelayConfig>();
        var scheduler = context.Services.GetService<IScheduler>() ?? Scheduler.Default;

        var stream = inputs[0].Delay(TimeSpan.FromSeconds(config.Seconds), scheduler);
        return [stream];
    }
}
