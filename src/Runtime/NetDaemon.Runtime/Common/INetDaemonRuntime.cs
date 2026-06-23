namespace NetDaemon.Runtime;

/// <summary>
/// The NetDaemon runtime interface.
/// </summary>
public interface INetDaemonRuntime : IAsyncDisposable
{
    /// <summary>
    /// Method that can be awaited to ensure that the runtime is fully started and initialized (initial connection is created and cache is initialized).
    /// </summary>
    Task WaitForInitializationAsync();

    /// <summary>
    /// Disposes all currently loaded applications and loads a fresh application context against the
    /// current Home Assistant connection, without requiring a reconnect. Use this to apply changes
    /// to dynamically provided applications (for example deployed flows) at runtime.
    /// If the runtime is not currently connected to Home Assistant this is a no-op; the new
    /// application context will be loaded on the next connect.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the reload.</param>
    Task ReloadAppsAsync(CancellationToken cancellationToken = default);
}
