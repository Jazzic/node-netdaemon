using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class FlowValidationTests
{
    private readonly ServiceProvider _provider;
    private readonly FlowCompiler _compiler;

    public FlowValidationTests()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new TestSignals());
        _provider = services.BuildServiceProvider();

        var registry = new NodeRegistry([typeof(TestSourceNode).Assembly]);
        _compiler = new FlowCompiler(registry, _provider.GetRequiredService<ILogger<FlowCompiler>>());
    }

    [Fact]
    public void UnknownNodeTypeIsReported()
    {
        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes = [new NodeInstance { Id = "x", Type = "nope" }]
        };

        _compiler.Validate(flow).Should().ContainMatch("*Unknown node type 'nope'*");
    }

    [Fact]
    public void DuplicateNodeIdIsReported()
    {
        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes =
            [
                new NodeInstance { Id = "dup", Type = "test.source" },
                new NodeInstance { Id = "dup", Type = "test.recorder" }
            ]
        };

        _compiler.Validate(flow).Should().ContainMatch("*Duplicate node id 'dup'*");
    }

    [Fact]
    public void UnknownPortIsReported()
    {
        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes =
            [
                new NodeInstance { Id = "s", Type = "test.source" },
                new NodeInstance { Id = "r", Type = "test.recorder" }
            ],
            Wires = [new Wire { FromNode = "s", FromPort = "nope", ToNode = "r", ToPort = "in" }]
        };

        _compiler.Validate(flow).Should().Contain(e => e.Contains("output port 'nope'", StringComparison.Ordinal));
    }

    [Fact]
    public void WireToUnknownNodeIsReported()
    {
        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes = [new NodeInstance { Id = "s", Type = "test.source" }],
            Wires = [new Wire { FromNode = "s", FromPort = "out", ToNode = "ghost", ToPort = "in" }]
        };

        _compiler.Validate(flow).Should().Contain(e => e.Contains("unknown node 'ghost'", StringComparison.Ordinal));
    }

    [Fact]
    public void CompileThrowsOnInvalidFlow()
    {
        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes = [new NodeInstance { Id = "x", Type = "nope" }]
        };

        var act = () => _compiler.Compile(flow, _provider);

        act.Should().Throw<FlowValidationException>()
            .Which.Errors.Should().NotBeEmpty();
    }

    [Fact]
    public void ValidFlowHasNoErrors()
    {
        var flow = new FlowDefinition
        {
            Id = "f",
            Nodes =
            [
                new NodeInstance { Id = "s", Type = "test.source" },
                new NodeInstance { Id = "r", Type = "test.recorder" }
            ],
            Wires = [new Wire { FromNode = "s", FromPort = "out", ToNode = "r", ToPort = "in" }]
        };

        _compiler.Validate(flow).Should().BeEmpty();
    }
}
