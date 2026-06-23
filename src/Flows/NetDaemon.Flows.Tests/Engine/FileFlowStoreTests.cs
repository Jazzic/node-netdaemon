using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Storage;

namespace NetDaemon.Flows.Tests.Engine;

public sealed class FileFlowStoreTests : IDisposable
{
    private readonly string _folder;
    private readonly FileFlowStore _store;

    public FileFlowStoreTests()
    {
        _folder = Path.Combine(Path.GetTempPath(), "ndflows_test_" + Guid.NewGuid().ToString("N"));
        _store = new FileFlowStore(
            Options.Create(new FlowStoreOptions { FlowsFolder = _folder }),
            NullLogger<FileFlowStore>.Instance);
    }

    [Fact]
    public async Task GetAllReturnsEmptyWhenFolderMissing()
    {
        (await _store.GetAllAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task SaveThenGetRoundTrips()
    {
        var flow = new FlowDefinition
        {
            Id = "my-flow",
            Name = "My Flow",
            Nodes = [new NodeInstance { Id = "n1", Type = "test.source" }]
        };

        await _store.SaveAsync(flow);
        var loaded = await _store.GetAsync("my-flow");

        loaded.Should().NotBeNull();
        loaded!.Name.Should().Be("My Flow");
        loaded.Nodes.Should().ContainSingle().Which.Id.Should().Be("n1");
    }

    [Fact]
    public async Task SaveStampsCurrentSchemaVersion()
    {
        var flow = new FlowDefinition { Id = "f", SchemaVersion = 0 };

        await _store.SaveAsync(flow);

        flow.SchemaVersion.Should().Be(FlowDefinition.CurrentSchemaVersion);
    }

    [Fact]
    public async Task GetMigratesOlderSchemaVersion()
    {
        Directory.CreateDirectory(_folder);
        // Write a document with an older schema version directly.
        await File.WriteAllTextAsync(
            Path.Combine(_folder, "old.json"),
            """{ "id": "old", "name": "Old", "schemaVersion": 0, "nodes": [], "wires": [] }""");

        var loaded = await _store.GetAsync("old");

        loaded.Should().NotBeNull();
        loaded!.SchemaVersion.Should().Be(FlowDefinition.CurrentSchemaVersion);
    }

    [Fact]
    public async Task GetAllReturnsAllSavedFlows()
    {
        await _store.SaveAsync(new FlowDefinition { Id = "a" });
        await _store.SaveAsync(new FlowDefinition { Id = "b" });

        (await _store.GetAllAsync()).Select(f => f.Id).Should().BeEquivalentTo("a", "b");
    }

    [Fact]
    public async Task DeleteRemovesFlow()
    {
        await _store.SaveAsync(new FlowDefinition { Id = "gone" });

        (await _store.DeleteAsync("gone")).Should().BeTrue();
        (await _store.GetAsync("gone")).Should().BeNull();
        (await _store.DeleteAsync("gone")).Should().BeFalse();
    }

    [Fact]
    public async Task InvalidIdIsRejected()
    {
        var act = async () => await _store.GetAsync("../escape");
        await act.Should().ThrowAsync<ArgumentException>();
    }

    public void Dispose()
    {
        if (Directory.Exists(_folder)) Directory.Delete(_folder, recursive: true);
    }
}
