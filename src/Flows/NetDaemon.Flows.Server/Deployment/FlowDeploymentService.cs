using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Storage;
using NetDaemon.Runtime;

namespace NetDaemon.Flows.Server.Deployment;

/// <summary>Validates stored flows and applies them to the running runtime.</summary>
public interface IFlowDeploymentService
{
    /// <summary>
    /// Validates the given flow (or all flows when <paramref name="flowId"/> is null) and, if valid,
    /// reloads the NetDaemon applications so the changes take effect.
    /// </summary>
    /// <param name="flowId">The flow to deploy, or null to deploy all.</param>
    /// <param name="cancellationToken">A cancellation token.</param>
    Task<DeployResultDto> DeployAsync(string? flowId, CancellationToken cancellationToken = default);
}

/// <inheritdoc />
public sealed class FlowDeploymentService : IFlowDeploymentService
{
    private readonly IFlowStore _store;
    private readonly IFlowCompiler _compiler;
    private readonly IFunctionNodeCompiler _functionCompiler;
    private readonly INetDaemonRuntime _runtime;
    private readonly ILogger<FlowDeploymentService> _logger;

    /// <summary>Creates the deployment service.</summary>
    public FlowDeploymentService(
        IFlowStore store,
        IFlowCompiler compiler,
        IFunctionNodeCompiler functionCompiler,
        INetDaemonRuntime runtime,
        ILogger<FlowDeploymentService> logger)
    {
        _store = store;
        _compiler = compiler;
        _functionCompiler = functionCompiler;
        _runtime = runtime;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<DeployResultDto> DeployAsync(string? flowId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<FlowDefinition> flows;
        if (flowId is null)
        {
            flows = await _store.GetAllAsync(cancellationToken).ConfigureAwait(false);
        }
        else
        {
            var single = await _store.GetAsync(flowId, cancellationToken).ConfigureAwait(false);
            if (single is null)
                return new DeployResultDto(false, [$"Flow '{flowId}' not found"]);
            flows = [single];
        }

        var errors = flows
            .Where(flow => flow.Enabled)
            .SelectMany(flow => _compiler.Validate(flow).Select(error => $"{flow.Id}: {error}"))
            .ToList();

        // Pre-compile inline function nodes so their compilation errors surface in the deploy response.
        foreach (var flow in flows.Where(f => f.Enabled))
        {
            foreach (var node in flow.Nodes.Where(n => n is { Enabled: true, Type: "flow.function" }))
            {
                var code = node.Config?["code"]?.GetValue<string>();
                if (string.IsNullOrWhiteSpace(code)) continue;
                try
                {
                    _functionCompiler.Compile(code);
                }
                catch (FunctionCompilationException ex)
                {
                    errors.AddRange(ex.Diagnostics.Select(d => $"{flow.Id}/{node.Id}: {d}"));
                }
            }
        }

        if (errors.Count > 0)
        {
            _logger.LogWarning("Deploy rejected: {Errors}", string.Join("; ", errors));
            return new DeployResultDto(false, errors);
        }

        await _runtime.ReloadAppsAsync(cancellationToken).ConfigureAwait(false);
        _logger.LogInformation("Deployed flows; runtime reloaded");
        return new DeployResultDto(true, []);
    }
}
