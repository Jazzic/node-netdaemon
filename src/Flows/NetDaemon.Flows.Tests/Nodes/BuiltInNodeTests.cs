using System.Reactive.Concurrency;
using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Reactive.Testing;
using Moq;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Nodes;
using NetDaemon.HassModel;
using NetDaemon.HassModel.Entities;

namespace NetDaemon.Flows.Tests.Nodes;

public class BuiltInNodeTests : ReactiveTest
{
    private static IServiceProvider EmptyProvider() => new ServiceCollection().BuildServiceProvider();

    [Fact]
    public void SwitchRoutesMatchedAndUnmatched()
    {
        var node = new SwitchNode();
        var ctx = new TestNodeContext(EmptyProvider(), new JsonObject { ["equalsValue"] = "on" });
        var input = new Subject<FlowMessage>();

        var outputs = node.Build(ctx, [input]);
        var matched = new List<string?>();
        var unmatched = new List<string?>();
        outputs[0].Subscribe(m => matched.Add(m.PayloadAs<string>()));
        outputs[1].Subscribe(m => unmatched.Add(m.PayloadAs<string>()));

        input.OnNext(new FlowMessage("on"));
        input.OnNext(new FlowMessage("off"));

        matched.Should().Equal("on");
        unmatched.Should().Equal("off");
    }

    [Fact]
    public void ChangeSetsPayloadAndTopic()
    {
        var node = new ChangeNode();
        var ctx = new TestNodeContext(EmptyProvider(),
            new JsonObject { ["setPayload"] = "new", ["setTopic"] = "t" });
        var input = new Subject<FlowMessage>();

        var outputs = node.Build(ctx, [input]);
        FlowMessage? result = null;
        outputs[0].Subscribe(m => result = m);

        input.OnNext(new FlowMessage("old", "oldtopic"));

        result!.PayloadAs<string>().Should().Be("new");
        result.Topic.Should().Be("t");
    }

    [Fact]
    public void DelayShiftsEmissionByConfiguredTime()
    {
        var scheduler = new TestScheduler();
        var services = new ServiceCollection();
        services.AddSingleton<IScheduler>(scheduler);
        var node = new DelayNode();
        var ctx = new TestNodeContext(services.BuildServiceProvider(), new JsonObject { ["seconds"] = 1 });
        var input = new Subject<FlowMessage>();

        var outputs = node.Build(ctx, [input]);
        var received = new List<FlowMessage>();
        outputs[0].Subscribe(received.Add);

        input.OnNext(new FlowMessage("x"));
        received.Should().BeEmpty("the message is delayed");

        scheduler.AdvanceBy(TimeSpan.FromSeconds(1).Ticks);
        received.Should().ContainSingle();
    }

    [Fact]
    public void InjectEmitsOnceWhenNoInterval()
    {
        var node = new InjectNode();
        var ctx = new TestNodeContext(EmptyProvider(),
            new JsonObject { ["payload"] = "ping", ["intervalSeconds"] = 0, ["emitOnStart"] = true });

        var outputs = node.Produce(ctx);
        var received = new List<string?>();
        outputs[0].Subscribe(m => received.Add(m.PayloadAs<string>()));

        received.Should().Equal("ping");
    }

    [Fact]
    public void InjectEmitsOnIntervalUsingScheduler()
    {
        var scheduler = new TestScheduler();
        var services = new ServiceCollection();
        services.AddSingleton<IScheduler>(scheduler);
        var node = new InjectNode();
        var ctx = new TestNodeContext(services.BuildServiceProvider(),
            new JsonObject { ["payload"] = "tick", ["intervalSeconds"] = 1, ["emitOnStart"] = true });

        var outputs = node.Produce(ctx);
        var count = 0;
        outputs[0].Subscribe(_ => count++);

        scheduler.AdvanceBy(TimeSpan.FromMilliseconds(2500).Ticks);
        count.Should().Be(3, "emits at t=0, t=1s and t=2s");
    }

    [Fact]
    public void StateTriggerEmitsOnMatchingChange()
    {
        var changes = new Subject<StateChange>();
        var ha = new Mock<IHaContext>();
        ha.Setup(h => h.StateAllChanges()).Returns(changes);
        ha.Setup(h => h.Entity(It.IsAny<string>())).Returns((string id) => new Entity(ha.Object, id));

        var services = new ServiceCollection();
        services.AddSingleton(ha.Object);
        var node = new StateTriggerNode();
        var ctx = new TestNodeContext(services.BuildServiceProvider(),
            new JsonObject { ["entityId"] = "light.x", ["toState"] = "on" });

        var outputs = node.Produce(ctx);
        var received = new List<string?>();
        outputs[0].Subscribe(m => received.Add(m.PayloadAs<string>()));

        changes.OnNext(Change("light.x", "off", "on"));   // matches
        changes.OnNext(Change("light.x", "on", "off"));   // wrong to-state
        changes.OnNext(Change("light.y", "off", "on"));   // wrong entity

        received.Should().Equal("on");
    }

    [Fact]
    public void CallServiceInvokesServicePerMessage()
    {
        var ha = new Mock<IHaContext>();
        var services = new ServiceCollection();
        services.AddSingleton(ha.Object);
        var node = new CallServiceNode();
        var ctx = new TestNodeContext(services.BuildServiceProvider(),
            new JsonObject { ["domain"] = "light", ["service"] = "turn_on", ["entityId"] = "light.x" });
        var input = new Subject<FlowMessage>();

        var outputs = node.Build(ctx, [input]);
        outputs[0].Subscribe(_ => { });

        input.OnNext(new FlowMessage("go"));

        ha.Verify(h => h.CallService("light", "turn_on", It.IsAny<ServiceTarget?>(), It.IsAny<object?>()),
            Times.Once);
    }

    private static StateChange Change(string entityId, string? oldState, string? newState)
    {
        var entity = new Entity(Mock.Of<IHaContext>(), entityId);
        return new StateChange(
            entity,
            new EntityState { EntityId = entityId, State = oldState },
            new EntityState { EntityId = entityId, State = newState });
    }
}
