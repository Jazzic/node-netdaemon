using System.Reactive.Concurrency;
using System.Reactive.Linq;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="InjectNode"/>.</summary>
public sealed class InjectConfig
{
    /// <summary>The payload to emit.</summary>
    [NodeConfigField(Label = "Payload")]
    public string? Payload { get; init; }

    /// <summary>When greater than zero, repeatedly emit on this interval (seconds).</summary>
    [NodeConfigField(Label = "Interval (s)", Control = NodeControl.Number)]
    public double IntervalSeconds { get; init; }

    /// <summary>Whether to emit a message immediately when the flow starts.</summary>
    [NodeConfigField(Label = "Emit on start", Control = NodeControl.Toggle)]
    public bool EmitOnStart { get; init; } = true;
}

/// <summary>A manual/timed trigger that injects a message on start and/or on an interval.</summary>
[FlowNode("flow.inject",
    Category = "function",
    DisplayName = "Inject",
    Color = "#a6bbcf",
    Icon = "play",
    Description = "Injects a message on start or on an interval")]
[FlowNodeConfig(typeof(InjectConfig))]
[OutputPort("out")]
public sealed class InjectNode : IFlowSourceNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Produce(INodeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var config = context.GetConfig<InjectConfig>();
        var scheduler = context.Services.GetService<IScheduler>() ?? Scheduler.Default;

        FlowMessage Make() => new(payload: config.Payload);

        IObservable<FlowMessage> stream;
        if (config.IntervalSeconds > 0)
        {
            var period = TimeSpan.FromSeconds(config.IntervalSeconds);
            var initialDelay = config.EmitOnStart ? TimeSpan.Zero : period;
            stream = Observable.Timer(initialDelay, period, scheduler).Select(_ => Make());
        }
        else
        {
            stream = config.EmitOnStart ? Observable.Return(Make()) : Observable.Never<FlowMessage>();
        }

        return [stream];
    }
}
