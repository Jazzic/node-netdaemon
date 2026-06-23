using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NetDaemon.Flows.Engine;
using NetDaemon.Flows.Nodes;
using NetDaemon.Flows.Server.Deployment;
using NetDaemon.Flows.Server.Diagnostics;

namespace NetDaemon.Flows.Server;

/// <summary>Service registration for the NetDaemon Flows backend server.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the Flows engine, deployment service, SignalR and the HTTP JSON options used by the
    /// REST API (camelCase, string enums) so the API and editor agree on serialization.
    /// </summary>
    /// <param name="services">The service collection.</param>
    public static IServiceCollection AddNetDaemonFlows(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Pass the built-in node library assembly explicitly so its [FlowNode] types are always
        // discovered, even before the runtime would otherwise load that assembly.
        services.AddNetDaemonFlowsEngine(typeof(StateTriggerNode).Assembly);
        services.AddSingleton<IFlowDeploymentService, FlowDeploymentService>();
        services.AddSignalR();

        // Capture logs into the ring buffer and bridge diagnostics/logs to SignalR.
        services.TryAddEnumerable(ServiceDescriptor.Singleton<ILoggerProvider, FlowLogLoggerProvider>());
        services.AddHostedService<FlowDiagnosticsBroadcaster>();

        services.ConfigureHttpJsonOptions(options =>
        {
            options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            options.SerializerOptions.PropertyNameCaseInsensitive = true;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        });

        return services;
    }
}
