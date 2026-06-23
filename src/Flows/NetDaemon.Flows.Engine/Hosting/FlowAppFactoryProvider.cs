using Microsoft.Extensions.Logging;
using NetDaemon.AppModel;
using NetDaemon.Flows.Engine.Storage;

namespace NetDaemon.Flows.Engine.Hosting;

/// <summary>
/// Contributes one <see cref="FlowAppFactory"/> per enabled flow to the AppModel. Registered as a
/// singleton <see cref="IAppFactoryProvider"/>, which <c>AppModelContext</c> enumerates on each
/// (re)load, so deployed flows become first-class NetDaemon apps with no Runtime changes.
/// </summary>
internal sealed class FlowAppFactoryProvider : IAppFactoryProvider
{
    private readonly IFlowStore _store;
    private readonly ILogger<FlowAppFactoryProvider> _logger;

    public FlowAppFactoryProvider(IFlowStore store, ILogger<FlowAppFactoryProvider> logger)
    {
        _store = store;
        _logger = logger;
    }

    public IReadOnlyCollection<IAppFactory> GetAppFactories()
    {
        // AppModel enumerates providers synchronously; the store is fast (local files).
        var flows = _store.GetAllAsync().GetAwaiter().GetResult();
        var factories = flows
            .Where(flow => flow.Enabled)
            .Select(IAppFactory (flow) => new FlowAppFactory(flow))
            .ToList();

        _logger.LogInformation("Discovered {Count} enabled flow(s)", factories.Count);
        return factories;
    }
}
