using System.Reactive.Linq;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Tests.Engine;

/// <summary>
/// Shared state injected into the test nodes so a test can feed source streams and observe what a
/// recorder node received. Registered as a singleton in the test service provider.
/// </summary>
internal sealed class TestSignals
{
    public Dictionary<string, IObservable<FlowMessage>> Sources { get; } =
        new(StringComparer.Ordinal);

    public List<FlowMessage> Recorded { get; } = [];
}

/// <summary>Config for <see cref="TestSourceNode"/>: which named source stream to emit.</summary>
internal sealed class TestSourceConfig
{
    [NodeConfigField(Label = "Channel")]
    public string Channel { get; init; } = "A";
}

/// <summary>A source node that emits the named stream supplied via <see cref="TestSignals"/>.</summary>
[FlowNode("test.source", Category = "test", DisplayName = "Test Source")]
[FlowNodeConfig(typeof(TestSourceConfig))]
[OutputPort("out", Label = "Out")]
internal sealed class TestSourceNode : IFlowSourceNode
{
    private readonly TestSignals _signals;

    public TestSourceNode(TestSignals signals)
    {
        _signals = signals;
    }

    public IReadOnlyList<IObservable<FlowMessage>> Produce(INodeContext context)
    {
        var config = context.GetConfig<TestSourceConfig>();
        var stream = _signals.Sources.GetValueOrDefault(config.Channel, Observable.Empty<FlowMessage>());
        return [stream];
    }
}

/// <summary>
/// A sink/recorder node with a pass-through output. Records every message it receives into
/// <see cref="TestSignals.Recorded"/>. The pass-through output lets the engine pump the pipeline.
/// </summary>
[FlowNode("test.recorder", Category = "test", DisplayName = "Test Recorder")]
[InputPort("in", Label = "In")]
[OutputPort("out", Label = "Out")]
internal sealed class TestRecorderNode : IFlowNode
{
    private readonly TestSignals _signals;

    public TestRecorderNode(TestSignals signals)
    {
        _signals = signals;
    }

    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        return [inputs[0].Do(message => _signals.Recorded.Add(message))];
    }
}

/// <summary>A processing node that maps the payload to uppercase, used to test transformation chains.</summary>
[FlowNode("test.upper", Category = "test", DisplayName = "Upper")]
[InputPort("in")]
[OutputPort("out")]
internal sealed class TestUpperNode : IFlowNode
{
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        return [inputs[0].Select(m => m.WithPayload(m.PayloadAs<string>()?.ToUpperInvariant()))];
    }
}
