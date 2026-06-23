using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetDaemon.Flows.Engine.Internal;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Storage;

/// <summary>Stores each sub-flow as a JSON file under <c>&lt;FlowsFolder&gt;/subflows</c>.</summary>
public sealed class FileSubflowStore : ISubflowStore
{
    private readonly string _folder;
    private readonly ILogger<FileSubflowStore> _logger;

    /// <summary>Creates the store.</summary>
    /// <param name="options">The flow store options (the subflows folder is derived from it).</param>
    /// <param name="logger">A logger.</param>
    public FileSubflowStore(IOptions<FlowStoreOptions> options, ILogger<FileSubflowStore> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _folder = Path.Combine(options.Value.FlowsFolder, "subflows");
        _logger = logger;
    }

    /// <inheritdoc />
    public SubflowDefinition? Resolve(string subflowId)
    {
        var path = PathFor(subflowId);
        if (!File.Exists(path)) return null;
        try
        {
            return JsonSerializer.Deserialize<SubflowDefinition>(File.ReadAllText(path), FlowJson.Options);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Failed to read sub-flow {Id}", subflowId);
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<SubflowDefinition>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(_folder)) return [];
        var subflows = new List<SubflowDefinition>();
        foreach (var file in Directory.EnumerateFiles(_folder, "*.json"))
        {
            var json = await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false);
            var subflow = JsonSerializer.Deserialize<SubflowDefinition>(json, FlowJson.Options);
            if (subflow is not null) subflows.Add(subflow);
        }
        return subflows;
    }

    /// <inheritdoc />
    public async Task<SubflowDefinition?> GetAsync(string id, CancellationToken cancellationToken = default)
    {
        var path = PathFor(id);
        if (!File.Exists(path)) return null;
        var json = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return JsonSerializer.Deserialize<SubflowDefinition>(json, FlowJson.Options);
    }

    /// <inheritdoc />
    public async Task SaveAsync(SubflowDefinition subflow, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(subflow);
        if (string.IsNullOrWhiteSpace(subflow.Id))
            throw new ArgumentException("Sub-flow id must be set", nameof(subflow));

        Directory.CreateDirectory(_folder);
        var json = JsonSerializer.Serialize(subflow, FlowJson.Options);
        await File.WriteAllTextAsync(PathFor(subflow.Id), json, cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public Task<bool> DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var path = PathFor(id);
        if (!File.Exists(path)) return Task.FromResult(false);
        File.Delete(path);
        return Task.FromResult(true);
    }

    private string PathFor(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0
            || id.Contains("..", StringComparison.Ordinal))
            throw new ArgumentException($"Invalid sub-flow id '{id}'", nameof(id));
        return Path.Combine(_folder, id + ".json");
    }
}
