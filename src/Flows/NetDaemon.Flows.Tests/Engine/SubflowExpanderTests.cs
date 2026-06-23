using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class SubflowExpanderTests
{
    private sealed class DictResolver(Dictionary<string, SubflowDefinition> map) : ISubflowResolver
    {
        public SubflowDefinition? Resolve(string subflowId) => map.GetValueOrDefault(subflowId);
    }

    // A sub-flow: @in:in -> upper -> @out:out
    private static SubflowDefinition UpperSubflow() => new()
    {
        Id = "upper",
        Inputs = [new SubflowPort("in")],
        Outputs = [new SubflowPort("out")],
        Nodes = [new NodeInstance { Id = "u", Type = "test.upper" }],
        Wires =
        [
            new Wire { FromNode = "@in", FromPort = "in", ToNode = "u", ToPort = "in" },
            new Wire { FromNode = "u", FromPort = "out", ToNode = "@out", ToPort = "out" },
        ],
    };

    [Fact]
    public void ExpandsInstanceWithNamespacedIdsAndReconnectedBoundaries()
    {
        var parent = new FlowDefinition
        {
            Id = "p",
            Nodes =
            [
                new NodeInstance { Id = "s", Type = "test.source" },
                new NodeInstance { Id = "sub", Type = "subflow:upper" },
                new NodeInstance { Id = "r", Type = "test.recorder" },
            ],
            Wires =
            [
                new Wire { FromNode = "s", FromPort = "out", ToNode = "sub", ToPort = "in" },
                new Wire { FromNode = "sub", FromPort = "out", ToNode = "r", ToPort = "in" },
            ],
        };

        var expanded = SubflowExpander.Expand(parent, new DictResolver(new() { ["upper"] = UpperSubflow() }));

        // Internal node is inlined with a namespaced id.
        expanded.Nodes.Select(n => n.Id).Should().BeEquivalentTo("s", "sub/u", "r");
        // Boundary wires reconnect source -> internal -> recorder.
        expanded.Wires.Should().Contain(w => w.FromNode == "s" && w.ToNode == "sub/u");
        expanded.Wires.Should().Contain(w => w.FromNode == "sub/u" && w.ToNode == "r");
        // No reserved endpoints leak into the flattened flow.
        expanded.Wires.Should().NotContain(w => w.FromNode == "@in" || w.ToNode == "@out");
    }

    [Fact]
    public void SubstitutesParametersIntoInternalNodeConfig()
    {
        var subflow = new SubflowDefinition
        {
            Id = "param",
            Inputs = [new SubflowPort("in")],
            Outputs = [new SubflowPort("out")],
            Parameters = [new SubflowParameter("word", "DEFAULT")],
            Nodes = [new NodeInstance { Id = "c", Type = "test.recorder", Config = new JsonObject { ["label"] = "${word}" } }],
            Wires = [new Wire { FromNode = "@in", FromPort = "in", ToNode = "c", ToPort = "in" }],
        };

        var parent = new FlowDefinition
        {
            Id = "p",
            Nodes = [new NodeInstance { Id = "sub", Type = "subflow:param", Config = new JsonObject { ["word"] = "HELLO" } }],
        };

        var expanded = SubflowExpander.Expand(parent, new DictResolver(new() { ["param"] = subflow }));

        var inlined = expanded.Nodes.Single(n => n.Id == "sub/c");
        inlined.Config!["label"]!.GetValue<string>().Should().Be("HELLO");
    }

    [Fact]
    public void RejectsRecursiveSubflow()
    {
        // Boundary-valid (@in/@out touch real nodes) but self-referential via an internal instance.
        var recursive = new SubflowDefinition
        {
            Id = "rec",
            Inputs = [new SubflowPort("in")],
            Outputs = [new SubflowPort("out")],
            Nodes =
            [
                new NodeInstance { Id = "a", Type = "test.upper" },
                new NodeInstance { Id = "inner", Type = "subflow:rec" },
                new NodeInstance { Id = "b", Type = "test.upper" },
            ],
            Wires =
            [
                new Wire { FromNode = "@in", FromPort = "in", ToNode = "a", ToPort = "in" },
                new Wire { FromNode = "a", FromPort = "out", ToNode = "inner", ToPort = "in" },
                new Wire { FromNode = "inner", FromPort = "out", ToNode = "b", ToPort = "in" },
                new Wire { FromNode = "b", FromPort = "out", ToNode = "@out", ToPort = "out" },
            ],
        };

        var parent = new FlowDefinition
        {
            Id = "p",
            Nodes = [new NodeInstance { Id = "sub", Type = "subflow:rec" }],
        };

        var act = () => SubflowExpander.Expand(parent, new DictResolver(new() { ["rec"] = recursive }));

        act.Should().Throw<FlowValidationException>()
            .Which.Errors.Should().Contain(e => e.Contains("Recursive", StringComparison.Ordinal));
    }

    [Fact]
    public void RejectsUnknownSubflow()
    {
        var parent = new FlowDefinition
        {
            Id = "p",
            Nodes = [new NodeInstance { Id = "sub", Type = "subflow:missing" }],
        };

        var act = () => SubflowExpander.Expand(parent, new DictResolver([]));

        act.Should().Throw<FlowValidationException>()
            .Which.Errors.Should().Contain(e => e.Contains("Unknown sub-flow 'missing'", StringComparison.Ordinal));
    }

    [Fact]
    public void ExpandedSubflowCompilesAndRuns()
    {
        var signals = new TestSignals();
        var subject = new Subject<FlowMessage>();
        signals.Sources["A"] = subject;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(signals);
        var provider = services.BuildServiceProvider();

        var registry = new NodeRegistry([typeof(TestSourceNode).Assembly]);
        var resolver = new DictResolver(new() { ["upper"] = UpperSubflow() });
        var compiler = new FlowCompiler(registry,
            provider.GetRequiredService<ILogger<FlowCompiler>>(), diagnostics: null, subflowResolver: resolver);

        var flow = new FlowDefinition
        {
            Id = "p",
            Nodes =
            [
                new NodeInstance { Id = "s", Type = "test.source", Config = new JsonObject { ["channel"] = "A" } },
                new NodeInstance { Id = "sub", Type = "subflow:upper" },
                new NodeInstance { Id = "r", Type = "test.recorder" },
            ],
            Wires =
            [
                new Wire { FromNode = "s", FromPort = "out", ToNode = "sub", ToPort = "in" },
                new Wire { FromNode = "sub", FromPort = "out", ToNode = "r", ToPort = "in" },
            ],
        };

        using var _ = compiler.Compile(flow, provider);

        subject.OnNext(new FlowMessage("hi"));

        // The message passed through the sub-flow's upper node.
        signals.Recorded.Single().PayloadAs<string>().Should().Be("HI");
    }
}
