namespace NetDaemon.AppModel;

/// <summary>
/// Provides a set of <see cref="IAppFactory"/> instances to the NetDaemon application model.
/// Register an implementation as a singleton in the service collection to contribute
/// additional applications (for example visually authored flows) that are loaded alongside
/// regular <c>[NetDaemonApp]</c> apps.
/// </summary>
public interface IAppFactoryProvider
{
    /// <summary>
    /// Gets the application factories contributed by this provider.
    /// </summary>
    IReadOnlyCollection<IAppFactory> GetAppFactories();
}
