using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Engine.Model;
using NetDaemon.Flows.Engine.Nodes;
using NetDaemon.Flows.Engine.Storage;
using NetDaemon.Flows.Server.Deployment;
using NetDaemon.HassModel;

namespace NetDaemon.Flows.Server;

/// <summary>Maps the Flows REST API onto an endpoint route builder.</summary>
public static class FlowsApiEndpoints
{
    /// <summary>Maps the <c>/api/*</c> Flows endpoints.</summary>
    /// <param name="endpoints">The endpoint route builder.</param>
    public static IEndpointRouteBuilder MapFlowsApi(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        var api = endpoints.MapGroup("/api");

        api.MapGet("/health", () => Results.Ok(new { status = "ok" }));

        api.MapGet("/flows", async (IFlowStore store) =>
            (await store.GetAllAsync().ConfigureAwait(false))
            .Select(f => new FlowSummaryDto(f.Id, f.Name, f.Enabled)));

        api.MapGet("/flows/{id}", async (string id, IFlowStore store) =>
            await store.GetAsync(id).ConfigureAwait(false) is { } flow
                ? Results.Ok(flow)
                : Results.NotFound());

        api.MapPut("/flows/{id}", async (string id, FlowDefinition flow, IFlowStore store) =>
        {
            // The route id is authoritative; bump the content version on each save.
            flow.Id = id;
            flow.FlowVersion += 1;
            await store.SaveAsync(flow).ConfigureAwait(false);
            return Results.Ok(new FlowSummaryDto(flow.Id, flow.Name, flow.Enabled));
        });

        api.MapDelete("/flows/{id}", async (string id, IFlowStore store) =>
            await store.DeleteAsync(id).ConfigureAwait(false) ? Results.NoContent() : Results.NotFound());

        api.MapPost("/flows/{id}/deploy", async (string id, IFlowDeploymentService deploy) =>
        {
            var result = await deploy.DeployAsync(id).ConfigureAwait(false);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });

        api.MapPost("/deploy", async (IFlowDeploymentService deploy) =>
        {
            var result = await deploy.DeployAsync(null).ConfigureAwait(false);
            return result.Success ? Results.Ok(result) : Results.BadRequest(result);
        });

        api.MapGet("/subflows", async (ISubflowStore store) =>
            (await store.GetAllAsync().ConfigureAwait(false)).Select(s => new { s.Id, s.Name }));

        api.MapGet("/subflows/{id}", async (string id, ISubflowStore store) =>
            await store.GetAsync(id).ConfigureAwait(false) is { } subflow ? Results.Ok(subflow) : Results.NotFound());

        api.MapPut("/subflows/{id}", async (string id, SubflowDefinition subflow, ISubflowStore store) =>
        {
            subflow.Id = id;
            await store.SaveAsync(subflow).ConfigureAwait(false);
            return Results.Ok(new { subflow.Id, subflow.Name });
        });

        api.MapDelete("/subflows/{id}", async (string id, ISubflowStore store) =>
            await store.DeleteAsync(id).ConfigureAwait(false) ? Results.NoContent() : Results.NotFound());

        api.MapGet("/nodes/manifest", (NodeManifestGenerator manifest) => manifest.GetManifest());

        api.MapGet("/catalog/entities", (IHaContext ha) =>
            ha.GetAllEntities().Select(e => new CatalogEntityDto(e.EntityId, e.State, e.Area)));

        api.MapGet("/logs", (IFlowLogBuffer logs, int? max) => logs.Recent(max ?? 500));

        api.MapPost("/flows/{id}/nodes/{nodeId}/trace", (string id, string nodeId, bool? enabled, IFlowDiagnostics diagnostics) =>
        {
            diagnostics.SetTraced(id, nodeId, enabled ?? true);
            return Results.Ok(new { flowId = id, nodeId, traced = enabled ?? true });
        });

        return endpoints;
    }
}
