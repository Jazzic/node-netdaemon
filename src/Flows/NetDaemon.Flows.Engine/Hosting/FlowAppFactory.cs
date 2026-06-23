using Microsoft.Extensions.DependencyInjection;
using NetDaemon.AppModel;
using NetDaemon.Flows.Engine.Model;

namespace NetDaemon.Flows.Engine.Hosting;

/// <summary>
/// An <see cref="IAppFactory"/> that creates a <see cref="FlowApp"/> for a single flow definition,
/// so deployed flows are loaded by the AppModel exactly like hand-written apps.
/// </summary>
internal sealed class FlowAppFactory : IAppFactory
{
    private readonly FlowDefinition _flow;

    public FlowAppFactory(FlowDefinition flow)
    {
        _flow = flow;
    }

    public object Create(IServiceProvider provider) =>
        ActivatorUtilities.CreateInstance<FlowApp>(provider, _flow);

    public string Id => $"flow.{_flow.Id}";

    public bool HasFocus => false;
}
