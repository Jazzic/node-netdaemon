using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NetDaemon.AppModel;
using NetDaemon.Flows.Abstractions;
using NetDaemon.Flows.Engine.Compilation;
using NetDaemon.Flows.Engine.Diagnostics;
using NetDaemon.Flows.Engine.Hosting;
using NetDaemon.Flows.Engine.Nodes;
using NetDaemon.Flows.Engine.Storage;

namespace NetDaemon.Flows.Engine;

/// <summary>
/// Service registration for the NetDaemon Flows engine.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers the flow engine: the node registry, reactive compiler, flow store, manifest generator
    /// and the <see cref="IAppFactoryProvider"/> that feeds deployed flows into the AppModel.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="nodeAssemblies">
    /// Additional assemblies to scan for <c>[FlowNode]</c> types, on top of the currently loaded
    /// assemblies. Pass the node library assemblies here so they are discovered even if the runtime
    /// has not otherwise loaded them yet.
    /// </param>
    public static IServiceCollection AddNetDaemonFlowsEngine(
        this IServiceCollection services,
        params Assembly[] nodeAssemblies)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton<INodeRegistry>(_ => new NodeRegistry(
            AppDomain.CurrentDomain.GetAssemblies().Concat(nodeAssemblies).Distinct()));
        services.TryAddSingleton<IFlowCompiler, FlowCompiler>();
        services.TryAddSingleton<IFlowStore, FileFlowStore>();
        services.TryAddSingleton<NodeManifestGenerator>();
        services.TryAddSingleton<IFunctionNodeCompiler, FunctionNodeCompiler>();
        services.TryAddSingleton<IFlowDiagnostics, FlowDiagnostics>();
        services.TryAddSingleton<IFlowLogBuffer>(_ => new FlowLogBuffer());
        services.TryAddSingleton<IFlowHost, FlowHost>();
        services.TryAddSingleton<ISubflowStore, FileSubflowStore>();
        services.TryAddSingleton<ISubflowResolver>(s => s.GetRequiredService<ISubflowStore>());

        // Default the flows folder to a "flows" subfolder of the NetDaemon configuration folder.
        services.AddOptions<FlowStoreOptions>()
            .Configure<IOptions<AppConfigurationLocationSetting>>((options, location) =>
            {
                var folder = location.Value.ApplicationConfigurationFolder ?? ".";
                options.FlowsFolder = Path.Combine(folder, "flows");
            });

        // Added (not TryAdd) so it coexists with the AppModel's own factory providers.
        services.AddSingleton<IAppFactoryProvider, FlowAppFactoryProvider>();

        return services;
    }
}
