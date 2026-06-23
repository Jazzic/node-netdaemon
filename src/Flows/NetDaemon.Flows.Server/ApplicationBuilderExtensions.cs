using Microsoft.AspNetCore.Builder;
using NetDaemon.Flows.Server.Hubs;

namespace NetDaemon.Flows.Server;

/// <summary>Application pipeline wiring for the NetDaemon Flows server.</summary>
public static class ApplicationBuilderExtensions
{
    /// <summary>
    /// Serves the editor SPA (static files with an index fallback), maps the Flows REST API and the
    /// realtime hub. Call after <see cref="ServiceCollectionExtensions.AddNetDaemonFlows"/>.
    /// </summary>
    /// <param name="app">The web application.</param>
    public static WebApplication UseNetDaemonFlows(this WebApplication app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Ingress rewrite must run before routing so the absolute API/hub routes match under a prefix.
        app.UseFlowsIngressPathBase();
        app.UseRouting();
        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.MapFlowsApi();
        app.MapHub<FlowsHub>("/hubs/flows");

        // SPA fallback so client-side routes resolve to the editor shell.
        app.MapFallbackToFile("index.html");

        return app;
    }
}
