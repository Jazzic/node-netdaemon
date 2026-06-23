using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetDaemon.Flows.Engine.Internal;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Storage;

/// <summary>
/// Stores each flow as a JSON file (<c>&lt;FlowsFolder&gt;/&lt;id&gt;.json</c>). Migrates documents whose
/// <see cref="FlowDefinition.SchemaVersion"/> is older than the current schema on load.
/// </summary>
public sealed class FileFlowStore : IFlowStore
{
    private readonly string _folder;
    private readonly ILogger<FileFlowStore> _logger;

    /// <summary>Creates the store.</summary>
    /// <param name="options">The store options (target folder).</param>
    /// <param name="logger">A logger.</param>
    public FileFlowStore(IOptions<FlowStoreOptions> options, ILogger<FileFlowStore> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _folder = options.Value.FlowsFolder;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<FlowDefinition>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_folder)) return [];

        var flows = new List<FlowDefinition>();
        foreach (var file in Directory.EnumerateFiles(_folder, "*.json"))
        {
            var flow = await ReadFileAsync(file, cancellationToken).ConfigureAwait(false);
            if (flow is not null) flows.Add(flow);
        }
        return flows;
    }

    /// <inheritdoc />
    public async Task<FlowDefinition?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        var path = PathFor(id);
        return File.Exists(path) ? await ReadFileAsync(path, cancellationToken).ConfigureAwait(false) : null;
    }

    /// <inheritdoc />
    public async Task SaveAsync(FlowDefinition flow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(flow);
        if (string.IsNullOrWhiteSpace(flow.Id))
            throw new ArgumentException("Flow id must be set", nameof(flow));

        Directory.CreateDirectory(_folder);
        flow.SchemaVersion = FlowDefinition.CurrentSchemaVersion;
        var json = JsonSerializer.Serialize(flow, FlowJson.Options);
        await File.WriteAllTextAsync(PathFor(flow.Id), json, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var path = PathFor(id);
        if (!File.Exists(path)) return Task.FromResult(false);
        File.Delete(path);
        return Task.FromResult(true);
    }

    private async Task<FlowDefinition?> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        try
        {
            var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            var flow = JsonSerializer.Deserialize<FlowDefinition>(json, FlowJson.Options);
            return flow is null ? null : Migrate(flow);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to read flow file {Path}", path);
            return null;
        }
    }

    private FlowDefinition Migrate(FlowDefinition flow)
    {
        if (flow.SchemaVersion < FlowDefinition.CurrentSchemaVersion)
        {
            _logger.LogInformation("Migrating flow {FlowId} from schema {Old} to {New}",
                flow.Id, flow.SchemaVersion, FlowDefinition.CurrentSchemaVersion);
            // Future schema migrations are applied here, step by step.
            flow.SchemaVersion = FlowDefinition.CurrentSchemaVersion;
        }
        return flow;
    }

    private string PathFor(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || id.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException($"Invalid flow id '{id}'", nameof(id));

        return Path.Combine(_folder, id + ".json");
    }
}
