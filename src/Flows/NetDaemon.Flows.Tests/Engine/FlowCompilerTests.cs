using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Reactive.Testing;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class FlowCompilerTests : ReactiveTest
{
    private readonly TestSignals _signals = new();
    private readonly ServiceProvider _provider;
    private readonly FlowCompiler _compiler;

    public FlowCompilerTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(_signals);
        _provider = services.BuildServiceProvider();

        var registry = new NodeRegistry([typeof(TestSourceNode).Assembly]);
        _compiler = new FlowCompiler(registry, _provider.GetRequiredService<ILogger<FlowCompiler>>());
    }

    private static NodeInstance Source(string id, string channel) => new()
    {
        Id = id,
        Type = "test.source",
        Config = new JsonObject { ["channel"] = channel }
    };

    private static NodeInstance Recorder(string id) => new() { Id = id, Type = "test.recorder" };

    private static Wire Connect(string from, string to) => new()
    {
        FromNode = from, FromPort = "out", ToNode = to, ToPort = "in"
    };

    [Fact]
    public void RoutesMessagesFromSourceToRecorder()
    {
        var subject = new Subject<FlowMessage>();
        _signals.Sources["A"] = subject;

        var flow = new FlowDefinition
        {
            Id = "f1",
            Nodes = [Source("s", "A"), Recorder("r")],
            Wires = [Connect("s", "r")]
        };

        using var _ = _compiler.Compile(flow, _provider);

        subject.OnNext(new FlowMessage("hello"));
        subject.OnNext(new FlowMessage("world"));

        _signals.Recorded.Select(m => m.PayloadAs<string>()).Should().Equal("hello", "world");
    }

    [Fact]
    public void AppliesTransformationChain()
    {
        var subject = new Subject<FlowMessage>();
        _signals.Sources["A"] = subject;

        var flow = new FlowDefinition
        {
            Id = "f2",
            Nodes =
            [
                Source("s", "A"),
                new NodeInstance { Id = "u", Type = "test.upper" },
                Recorder("r")
            ],
            Wires =
            [
                new Wire { FromNode = "s", FromPort = "out", ToNode = "u", ToPort = "in" },
                new Wire { FromNode = "u", FromPort = "out", ToNode = "r", ToPort = "in" }
            ]
        };

        using var _ = _compiler.Compile(flow, _provider);

        subject.OnNext(new FlowMessage("abc"));

        _signals.Recorded.Single().PayloadAs<string>().Should().Be("ABC");
    }

    [Fact]
    public void MergesMultipleWiresIntoOneInputPort()
    {
        var a = new Subject<FlowMessage>();
        var b = new Subject<FlowMessage>();
        _signals.Sources["A"] = a;
        _signals.Sources["B"] = b;

        var flow = new FlowDefinition
        {
            Id = "f3",
            Nodes = [Source("sa", "A"), Source("sb", "B"), Recorder("r")],
            Wires = [Connect("sa", "r"), Connect("sb", "r")]
        };

        using var _ = _compiler.Compile(flow, _provider);

        a.OnNext(new FlowMessage("from-a"));
        b.OnNext(new FlowMessage("from-b"));

        _signals.Recorded.Select(m => m.PayloadAs<string>())
            .Should().BeEquivalentTo("from-a", "from-b");
    }

    [Fact]
    public void DisposeTearsDownSubscriptions()
    {
        var subject = new Subject<FlowMessage>();
        _signals.Sources["A"] = subject;

        var flow = new FlowDefinition
        {
            Id = "f4",
            Nodes = [Source("s", "A"), Recorder("r")],
            Wires = [Connect("s", "r")]
        };

        var running = _compiler.Compile(flow, _provider);
        subject.OnNext(new FlowMessage("before"));

        running.Dispose();
        subject.OnNext(new FlowMessage("after"));

        _signals.Recorded.Select(m => m.PayloadAs<string>()).Should().Equal("before");
    }

    [Fact]
    public void EmitsAtVirtualTimeOnTestScheduler()
    {
        var scheduler = new TestScheduler();
        _signals.Sources["A"] = scheduler.CreateColdObservable(
            OnNext(10, new FlowMessage("t10")),
            OnNext(20, new FlowMessage("t20")));

        var flow = new FlowDefinition
        {
            Id = "f5",
            Nodes = [Source("s", "A"), Recorder("r")],
            Wires = [Connect("s", "r")]
        };

        using var _ = _compiler.Compile(flow, _provider);

        scheduler.AdvanceTo(15);
        _signals.Recorded.Should().HaveCount(1);

        scheduler.AdvanceTo(25);
        _signals.Recorded.Select(m => m.PayloadAs<string>()).Should().Equal("t10", "t20");
    }

    [Fact]
    public void DisabledMiddleNodeBreaksTheChain()
    {
        var subject = new Subject<FlowMessage>();
        _signals.Sources["A"] = subject;

        var flow = new FlowDefinition
        {
            Id = "fmid",
            Nodes =
            [
                Source("s", "A"),
                new NodeInstance { Id = "u", Type = "test.upper", Enabled = false },
                Recorder("r"),
            ],
            Wires =
            [
                new Wire { FromNode = "s", FromPort = "out", ToNode = "u", ToPort = "in" },
                new Wire { FromNode = "u", FromPort = "out", ToNode = "r", ToPort = "in" },
            ],
        };

        using var _ = _compiler.Compile(flow, _provider);

        subject.OnNext(new FlowMessage("abc"));

        // The disabled node is omitted, so messages routed through it never reach the recorder.
        _signals.Recorded.Should().BeEmpty();
    }

    [Fact]
    public void DisabledNodeIsNotCompiled()
    {
        var subject = new Subject<FlowMessage>();
        _signals.Sources["A"] = subject;

        var flow = new FlowDefinition
        {
            Id = "f6",
            Nodes = [Source("s", "A"), new NodeInstance { Id = "r", Type = "test.recorder", Enabled = false }],
            Wires = [Connect("s", "r")]
        };

        using var _ = _compiler.Compile(flow, _provider);

        subject.OnNext(new FlowMessage("x"));

        _signals.Recorded.Should().BeEmpty();
    }
}
