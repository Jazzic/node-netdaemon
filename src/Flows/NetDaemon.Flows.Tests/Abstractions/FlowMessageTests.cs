using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Tests.Abstractions;

public class FlowMessageTests
{
    [Fact]
    public void DefaultMetaIsEmptyAndCorrelationIdIsGenerated()
    {
        var message = new FlowMessage();

        message.Payload.Should().BeNull();
        message.Topic.Should().BeNull();
        message.Meta.Should().NotBeNull().And.BeEmpty();
        message.CorrelationId.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public void ConstructorAssignsAllValues()
    {
        var correlationId = Guid.NewGuid();
        var meta = new Dictionary<string, object?> { ["k"] = 1 };

        var message = new FlowMessage(payload: 42, topic: "t", meta: meta, correlationId: correlationId);

        message.Payload.Should().Be(42);
        message.Topic.Should().Be("t");
        message.Meta.Should().ContainKey("k").WhoseValue.Should().Be(1);
        message.CorrelationId.Should().Be(correlationId);
    }

    [Fact]
    public void PayloadAsReturnsValueWhenTypeMatches()
    {
        var message = new FlowMessage(payload: "hello");

        message.PayloadAs<string>().Should().Be("hello");
    }

    [Fact]
    public void PayloadAsReturnsDefaultWhenTypeDoesNotMatch()
    {
        var message = new FlowMessage(payload: "hello");

        message.PayloadAs<int>().Should().Be(0);
        message.PayloadAs<FlowMessage>().Should().BeNull();
    }

    [Fact]
    public void WithPayloadPreservesCorrelationIdAndTopic()
    {
        var original = new FlowMessage(payload: 1, topic: "t");

        var derived = original.WithPayload("two");

        derived.Payload.Should().Be("two");
        derived.Topic.Should().Be("t");
        derived.CorrelationId.Should().Be(original.CorrelationId);
        original.Payload.Should().Be(1, "the original message is immutable");
    }
}
