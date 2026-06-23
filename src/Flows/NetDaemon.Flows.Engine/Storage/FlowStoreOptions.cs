namespace NetDaemon.Flows.Engine.Storage;

/// <summary>Options for the file-based flow store.</summary>
public sealed class FlowStoreOptions
{
    /// <summary>
    /// The folder under which flow JSON files are stored. Defaults to a <c>flows</c> subfolder of the
    /// NetDaemon application configuration folder.
    /// </summary>
    public string FlowsFolder { get; set; } = "flows";
}
