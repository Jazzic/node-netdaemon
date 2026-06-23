using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Nodes;

namespace NetDaemon.Flows.Tests.Engine;

public class NodeRegistryTests
{
    private static NodeRegistry CreateRegistry() => new([typeof(TestSourceNode).Assembly]);

    [Fact]
    public void ReflectsSourceNodeDescriptor()
    {
        var descriptor = CreateRegistry().GetDescriptor("test.source");

        descriptor.Should().NotBeNull();
        descriptor!.IsSource.Should().BeTrue();
        descriptor.Category.Should().Be("test");
        descriptor.DisplayName.Should().Be("Test Source");
        descriptor.Outputs.Select(p => p.Id).Should().Equal("out");
        descriptor.Inputs.Should().BeEmpty();
    }

    [Fact]
    public void ReflectsProcessingNodePortsAndConfig()
    {
        var registry = CreateRegistry();

        var recorder = registry.GetDescriptor("test.recorder");
        recorder!.IsSource.Should().BeFalse();
        recorder.Inputs.Select(p => p.Id).Should().Equal("in");
        recorder.Outputs.Select(p => p.Id).Should().Equal("out");

        var source = registry.GetDescriptor("test.source");
        source!.Config.Select(c => c.Key).Should().Contain("Channel");
    }

    [Fact]
    public void ResolveNodeTypeReturnsClrType()
    {
        CreateRegistry().ResolveNodeType("test.source").Should().Be<TestSourceNode>();
    }

    [Fact]
    public void UnknownTypeReturnsNull()
    {
        CreateRegistry().GetDescriptor("does.not.exist").Should().BeNull();
        CreateRegistry().ResolveNodeType("does.not.exist").Should().BeNull();
    }

    [Fact]
    public void ManifestGeneratorMergesDynamicProviders()
    {
        var registry = CreateRegistry();
        var dynamic = new StubDynamicProvider(new NodeDescriptor
        {
            Type = "dyn.node",
            Category = "dynamic",
            DisplayName = "Dynamic",
            Color = "#000"
        });

        var manifest = new NodeManifestGenerator(registry, [dynamic]).GetManifest();

        manifest.Select(n => n.Type).Should().Contain("test.source").And.Contain("dyn.node");
    }

    private sealed class StubDynamicProvider : IDynamicNodeProvider
    {
        private readonly NodeDescriptor _descriptor;
        public StubDynamicProvider(NodeDescriptor descriptor) => _descriptor = descriptor;
        public IReadOnlyList<NodeDescriptor> GetNodes() => [_descriptor];
    }
}
