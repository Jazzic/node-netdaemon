using System.Runtime.Loader;
using NetDaemon.AppModel;
using NetDaemon.Extensions.Logging;
using NetDaemon.Extensions.Scheduler;
using NetDaemon.Extensions.Tts;
using NetDaemon.Runtime;
using NetDaemon.HassModel.Integration;
using NetDaemon.Extensions.MqttEntityManager;
using NetDaemon.Flows.Server;
#pragma warning disable CA1812

// This assembly is not referenced directly by the host so we have to force load it
// so it will be available for source deployment scenarios.
_ = AssemblyLoadContext.Default.LoadFromAssemblyPath(typeof(IntegrationHaContextExtensions).Assembly.Location);

try
{
    var builder = WebApplication.CreateBuilder(args);

    // The NetDaemon daemon itself is wired exactly as in NetDaemon.Host.Default, but hosted
    // in-process alongside Kestrel so the Flows web UI/backend can run in the same process.
    builder.Host
        .UseNetDaemonAppSettings()
        .UseNetDaemonDefaultLogging()
        .UseNetDaemonRuntime()
        .UseNetDaemonTextToSpeech()
        .UseNetDaemonMqttEntityManagement();

    builder.Services
        .AddAppsFromSource()
        .AddNetDaemonStateManager()
        .AddNetDaemonScheduler();

    // Register the Flows engine, REST API, realtime hub and static SPA hosting.
    builder.Services.AddNetDaemonFlows();

    var app = builder.Build();

    app.UseNetDaemonFlows();

    await app.RunAsync().ConfigureAwait(false);
}
catch (OperationCanceledException) { } // Ignore
catch (Exception e)
{
    Console.WriteLine($"Failed to start host... {e}");
    throw;
}
