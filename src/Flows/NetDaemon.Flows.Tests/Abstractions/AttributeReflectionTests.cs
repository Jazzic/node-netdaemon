using System.Reflection;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Tests.Abstractions;

public class AttributeReflectionTests
{
    [FlowNode("sample.node",
        Category = "samples",
        DisplayName = "Sample Node",
        Color = "#ff0000",
        Icon = "bolt",
        Description = "A sample node")]
    [InputPort("in", Label = "Input")]
    [OutputPort("matched", Label = "Matched")]
    [OutputPort("unmatched", Label = "Unmatched")]
    private sealed class SampleNode : IFlowNode
    {
        public IReadOnlyList<IObservable<FlowMessage>> Build(
            INodeContext context,
            IReadOnlyList<IObservable<FlowMessage>> inputs) => inputs;
    }

    private sealed class SampleConfig
    {
        [NodeConfigField(Label = "Entity", Control = NodeControl.EntityPicker, Required = true)]
        public string? EntityId { get; init; }

        [NodeConfigField(Control = NodeControl.Select, Options = ["on", "off"])]
        public string? ToState { get; init; }
    }

    [Fact]
    public void FlowNodeAttributeExposesMetadata()
    {
        var attr = typeof(SampleNode).GetCustomAttribute<FlowNodeAttribute>();

        attr.Should().NotBeNull();
        attr!.Type.Should().Be("sample.node");
        attr.Category.Should().Be("samples");
        attr.DisplayName.Should().Be("Sample Node");
        attr.Color.Should().Be("#ff0000");
        attr.Icon.Should().Be("bolt");
        attr.Description.Should().Be("A sample node");
    }

    [Fact]
    public void PortAttributesPreserveDeclarationOrder()
    {
        var inputs = typeof(SampleNode).GetCustomAttributes<InputPortAttribute>().ToList();
        var outputs = typeof(SampleNode).GetCustomAttributes<OutputPortAttribute>().ToList();

        inputs.Select(p => p.Id).Should().Equal("in");
        // Output ports must keep declaration order so they map to returned observables by index
        outputs.Select(p => p.Id).Should().Equal("matched", "unmatched");
        outputs.Select(p => p.Label).Should().Equal("Matched", "Unmatched");
    }

    [Fact]
    public void NodeConfigFieldAttributeDescribesControls()
    {
        var entityField = typeof(SampleConfig).GetProperty(nameof(SampleConfig.EntityId))!
            .GetCustomAttribute<NodeConfigFieldAttribute>();
        var stateField = typeof(SampleConfig).GetProperty(nameof(SampleConfig.ToState))!
            .GetCustomAttribute<NodeConfigFieldAttribute>();

        entityField.Should().NotBeNull();
        entityField!.Control.Should().Be(NodeControl.EntityPicker);
        entityField.Required.Should().BeTrue();
        entityField.Label.Should().Be("Entity");

        stateField.Should().NotBeNull();
        stateField!.Control.Should().Be(NodeControl.Select);
        stateField.Options.Should().Equal("on", "off");
        stateField.Required.Should().BeFalse();
    }
}
