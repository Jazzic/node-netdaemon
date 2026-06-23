namespace NetDaemon.AppModel;

/// <summary>
/// Creates an instance of an application. Implement this together with
/// <see cref="IAppFactoryProvider"/> to feed externally-defined applications
/// (for example visually authored flows) into the NetDaemon application model.
/// </summary>
public interface IAppFactory
{
    /// <summary>
    /// Creates the application instance, resolving any dependencies from the supplied
    /// (per application scoped) service provider.
    /// </summary>
    /// <param name="provider">The per-application scoped service provider.</param>
    /// <returns>The created application instance, or <c>null</c>.</returns>
    object? Create(IServiceProvider provider);

    /// <summary>
    /// Gets the unique id of the application this factory creates.
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Gets a value indicating whether this application is marked with focus (development only).
    /// </summary>
    bool HasFocus { get; }
}
