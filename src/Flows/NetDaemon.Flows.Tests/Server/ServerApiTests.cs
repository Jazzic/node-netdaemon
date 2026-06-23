using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Storage;
using NetDaemon.Flows.Server;
using NetDaemon.Flows.Server.Hubs;
using NetDaemon.HassModel;
using NetDaemon.HassModel.Entities;
using NetDaemon.Runtime;

namespace NetDaemon.Flows.Tests.Server;

public sealed class ServerApiTests : IAsyncLifetime
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ndflows_srv_" + Guid.NewGuid().ToString("N"));
    private WebApplication _app = null!;
    private HttpClient _client = null!;
    private readonly Mock<INetDaemonRuntime> _runtime = new();

    public async Task InitializeAsync()
    {
        var ha = new Mock<IHaContext>();
        ha.Setup(h => h.GetAllEntities())
            .Returns([new Entity(ha.Object, "light.x"), new Entity(ha.Object, "sensor.y")]);

        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        builder.Services.AddSingleton(ha.Object);
        builder.Services.AddSingleton(_runtime.Object);
        builder.Services.AddNetDaemonFlows();
        builder.Services.PostConfigure<FlowStoreOptions>(o => o.FlowsFolder = _folder);

        _app = builder.Build();
        _app.MapFlowsApi();
        _app.MapHub<FlowsHub>("/hubs/flows");
        await _app.StartAsync();
        _client = _app.GetTestClient();
    }

    private static FlowDefinition ValidFlow(string id) => new()
    {
        Id = id,
        Name = "Flow " + id,
        Nodes =
        [
            new NodeInstance { Id = "t", Type = "ha.state-trigger" },
            new NodeInstance { Id = "a", Type = "ha.call-service" }
        ],
        Wires = [new Wire { FromNode = "t", FromPort = "out", ToNode = "a", ToPort = "in" }]
    };

    [Fact]
    public async Task PutThenGetRoundTrips()
    {
        var put = await _client.PutAsJsonAsync("/api/flows/f1", ValidFlow("f1"), Json);
        put.EnsureSuccessStatusCode();

        var got = await _client.GetFromJsonAsync<FlowDefinition>("/api/flows/f1", Json);
        got.Should().NotBeNull();
        got!.Name.Should().Be("Flow f1");
        got.Nodes.Should().HaveCount(2);
    }

    [Fact]
    public async Task ListReturnsAllFlows()
    {
        await _client.PutAsJsonAsync("/api/flows/a", ValidFlow("a"), Json);
        await _client.PutAsJsonAsync("/api/flows/b", ValidFlow("b"), Json);

        var list = await _client.GetFromJsonAsync<List<FlowSummaryDto>>("/api/flows", Json);
        list!.Select(f => f.Id).Should().BeEquivalentTo("a", "b");
    }

    [Fact]
    public async Task DeleteRemovesFlow()
    {
        await _client.PutAsJsonAsync("/api/flows/gone", ValidFlow("gone"), Json);

        (await _client.DeleteAsync("/api/flows/gone")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await _client.GetAsync("/api/flows/gone")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task DeployValidFlowReloadsRuntime()
    {
        await _client.PutAsJsonAsync("/api/flows/ok", ValidFlow("ok"), Json);

        var response = await _client.PostAsync("/api/deploy", content: null);

        response.EnsureSuccessStatusCode();
        _runtime.Verify(r => r.ReloadAppsAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeployInvalidFlowReturnsBadRequestWithoutReload()
    {
        var invalid = new FlowDefinition
        {
            Id = "bad",
            Nodes = [new NodeInstance { Id = "x", Type = "does.not.exist" }]
        };
        await _client.PutAsJsonAsync("/api/flows/bad", invalid, Json);

        var response = await _client.PostAsync("/api/flows/bad/deploy", content: null);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var result = await response.Content.ReadFromJsonAsync<DeployResultDto>(Json);
        result!.Success.Should().BeFalse();
        result.Errors.Should().NotBeEmpty();
        _runtime.Verify(r => r.ReloadAppsAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ManifestIncludesBuiltInNodes()
    {
        var manifest = await _client.GetStringAsync("/api/nodes/manifest");

        manifest.Should().Contain("ha.state-trigger").And.Contain("ha.call-service");
    }

    [Fact]
    public async Task CatalogReturnsEntities()
    {
        var entities = await _client.GetFromJsonAsync<List<CatalogEntityDto>>("/api/catalog/entities", Json);

        entities!.Select(e => e.EntityId).Should().Contain("light.x");
    }

    [Fact]
    public async Task HealthReturnsOk()
    {
        (await _client.GetAsync("/api/health")).EnsureSuccessStatusCode();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}
