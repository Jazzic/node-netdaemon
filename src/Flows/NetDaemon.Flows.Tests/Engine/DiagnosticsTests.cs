using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class DiagnosticsTests
{
    [Fact]
    public void TracedFlagRoundTrips()
    {
        var diag = new FlowDiagnostics();
        diag.IsTraced("f", "n").Should().BeFalse();

        diag.SetTraced("f", "n", true);
        diag.IsTraced("f", "n").Should().BeTrue();

        diag.SetTraced("f", "n", false);
        diag.IsTraced("f", "n").Should().BeFalse();
    }

    [Fact]
    public void PublishesTracesAndStatuses()
    {
        var diag = new FlowDiagnostics();
        var traces = new List<NodeTrace>();
        var statuses = new List<NodeStatusUpdate>();
        diag.Traces.Subscribe(traces.Add);
        diag.Statuses.Subscribe(statuses.Add);

        diag.PublishTrace(new NodeTrace("f", "n", "out", "p", null));
        diag.PublishStatus(new NodeStatusUpdate("f", "n", new NodeStatus("green", "ok")));

        traces.Should().ContainSingle().Which.Payload.Should().Be("p");
        statuses.Should().ContainSingle().Which.Status.Text.Should().Be("ok");
    }

    [Fact]
    public void CompilerEmitsTraceForTracedNodeOnly()
    {
        var signals = new TestSignals();
        var subject = new Subject<FlowMessage>();
        signals.Sources["A"] = subject;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(signals);
        var provider = services.BuildServiceProvider();

        var diag = new FlowDiagnostics();
        var registry = new NodeRegistry([typeof(TestSourceNode).Assembly]);
        var compiler = new FlowCompiler(registry, provider.GetRequiredService<ILogger<FlowCompiler>>(), diag);

        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes =
            [
                new NodeInstance { Id = "s", Type = "test.source", Config = new JsonObject { ["channel"] = "A" } },
                new NodeInstance { Id = "r", Type = "test.recorder" },
            ],
            Wires = [new Wire { FromNode = "s", FromPort = "out", ToNode = "r", ToPort = "in" }],
        };

        var traces = new List<NodeTrace>();
        diag.Traces.Subscribe(traces.Add);

        using var _ = compiler.Compile(flow, provider);

        // No trace before enabling
        subject.OnNext(new FlowMessage("a"));
        traces.Should().BeEmpty();

        diag.SetTraced("f", "s", true);
        subject.OnNext(new FlowMessage("b"));

        traces.Should().ContainSingle().Which.NodeId.Should().Be("s");
    }

    [Fact]
    public void LogBufferRetainsRecentAndEvictsOldest()
    {
        var buffer = new FlowLogBuffer(capacity: 3);
        for (var i = 0; i < 5; i++)
            buffer.Add(new FlowLogEntry(i, "Information", "Cat", $"m{i}"));

        var recent = buffer.Recent();
        recent.Select(e => e.Message).Should().Equal("m2", "m3", "m4");
    }

    [Fact]
    public void LogBufferStreamsNewEntries()
    {
        var buffer = new FlowLogBuffer();
        var seen = new List<string>();
        buffer.Stream.Subscribe(e => seen.Add(e.Message));

        buffer.Add(new FlowLogEntry(1, "Information", "Cat", "hello"));

        seen.Should().Equal("hello");
    }
}
