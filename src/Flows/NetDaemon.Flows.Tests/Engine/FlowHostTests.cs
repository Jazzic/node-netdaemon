using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Hosting;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class FlowHostTests
{
    private static FlowDefinition Flow(string id, string channel) => new()
    {
        Id = id,
        Nodes =
        [
            new NodeInstance { Id = "s", Type = "test.source", Config = new JsonObject { ["channel"] = channel } },
            new NodeInstance { Id = "r", Type = "test.recorder" },
        ],
        Wires = [new Wire { FromNode = "s", FromPort = "out", ToNode = "r", ToPort = "in" }],
    };

    [Fact]
    public void ReloadOneFlowDoesNotDisturbOthers()
    {
        var signals = new TestSignals();
        var a = new Subject<FlowMessage>();
        var b = new Subject<FlowMessage>();
        signals.Sources["A"] = a;
        signals.Sources["B"] = b;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(signals);
        services.AddSingleton<INodeRegistry>(new NodeRegistry([typeof(TestSourceNode).Assembly]));
        services.AddSingleton<IFlowCompiler, FlowCompiler>();
        var provider = services.BuildServiceProvider();

        var host = new FlowHost(
            provider,
            provider.GetRequiredService<IFlowCompiler>(),
            provider.GetRequiredService<ILogger<FlowHost>>());

        host.StartFlow(Flow("a", "A"));
        host.StartFlow(Flow("b", "B"));
        host.RunningFlowIds.Should().BeEquivalentTo("a", "b");

        a.OnNext(new FlowMessage("a1"));
        b.OnNext(new FlowMessage("b1"));
        signals.Recorded.Should().HaveCount(2);

        // Reload only flow "a"; flow "b" must keep running on the same subscription.
        host.ReloadFlow(Flow("a", "A"));

        b.OnNext(new FlowMessage("b2"));   // b untouched -> recorded exactly once more
        a.OnNext(new FlowMessage("a2"));   // a rebuilt -> recorded exactly once more

        signals.Recorded.Select(m => m.PayloadAs<string>())
            .Should().Equal("a1", "b1", "b2", "a2");
    }

    [Fact]
    public void StopFlowRemovesIt()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new TestSignals());
        services.AddSingleton<INodeRegistry>(new NodeRegistry([typeof(TestSourceNode).Assembly]));
        services.AddSingleton<IFlowCompiler, FlowCompiler>();
        var provider = services.BuildServiceProvider();
        var host = new FlowHost(provider, provider.GetRequiredService<IFlowCompiler>(),
            provider.GetRequiredService<ILogger<FlowHost>>());

        host.StartFlow(Flow("a", "A"));
        host.StopFlow("a");

        host.RunningFlowIds.Should().BeEmpty();
    }
}
