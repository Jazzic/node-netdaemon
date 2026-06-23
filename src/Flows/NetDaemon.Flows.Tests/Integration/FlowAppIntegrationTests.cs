using System.Reactive.Subjects;
using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NetDaemon.AppModel;
using NetDaemon.Flows.Engine;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Storage;
using NetDaemon.HassModel;
using NetDaemon.HassModel.Entities;

namespace NetDaemon.Flows.Tests.Integration;

/// <summary>
/// Golden test for the integration seam: a flow persisted to the store is loaded through the real
/// public <see cref="IAppModel"/> API (which enumerates the <c>FlowAppFactoryProvider</c>), runs as a
/// first-class app, reacts to Home Assistant state changes, and tears down cleanly on dispose.
/// </summary>
public sealed class FlowAppIntegrationTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ndflows_it_" + Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task FlowLoadsRunsAndDisposesThroughAppModel()
    {
        var changes = new Subject<StateChange>();
        var ha = new Mock<IHaContext>();
        ha.Setup(h => h.StateAllChanges()).Returns(changes);
        ha.Setup(h => h.Entity(It.IsAny<string>())).Returns((string id) => new Entity(ha.Object, id));

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(ha.Object);
        services.AddNetDaemonAppModel();
        services.AddNetDaemonFlowsEngine();
        services.PostConfigure<FlowStoreOptions>(o => o.FlowsFolder = _folder);
        await using var provider = services.BuildServiceProvider();

        await provider.GetRequiredService<IFlowStore>().SaveAsync(new FlowDefinition
        {
            Id = "lights",
            Name = "Motion lights",
            Nodes =
            [
                new NodeInstance
                {
                    Id = "t",
                    Type = "ha.state-trigger",
                    Config = new JsonObject { ["entityId"] = "binary_sensor.motion", ["toState"] = "on" }
                },
                new NodeInstance
                {
                    Id = "a",
                    Type = "ha.call-service",
                    Config = new JsonObject
                    {
                        ["domain"] = "light",
                        ["service"] = "turn_on",
                        ["entityId"] = "light.entryway"
                    }
                }
            ],
            Wires = [new Wire { FromNode = "t", FromPort = "out", ToNode = "a", ToPort = "in" }]
        });

        var appModel = provider.GetRequiredService<IAppModel>();
        var context = await appModel.LoadNewApplicationContext(CancellationToken.None);

        // The flow is loaded as a first-class app and is running.
        var app = context.Applications.SingleOrDefault(a => a.Id == "flow.lights");
        app.Should().NotBeNull();
        app!.State.Should().Be(ApplicationState.Running);

        // A matching state change drives the service call.
        changes.OnNext(Change("binary_sensor.motion", "off", "on"));
        ha.Verify(h => h.CallService("light", "turn_on", It.IsAny<ServiceTarget?>(), It.IsAny<object?>()),
            Times.Once);

        // After disposal the subscription tree is torn down and further changes are ignored.
        await context.DisposeAsync();
        changes.OnNext(Change("binary_sensor.motion", "off", "on"));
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

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}
