namespace NetDaemon.Flows.Engine.Model;

/// <summary>
/// A directed connection from a node's output port to another node's input port.
/// </summary>
public sealed class Wire
{
    /// <summary>The id of the source node.</summary>
    public string FromNode { get; set; } = "";

    /// <summary>The output port id on the source node.</summary>
    public string FromPort { get; set; } = "";

    /// <summary>The id of the target node.</summary>
    public string ToNode { get; set; } = "";

    /// <summary>The input port id on the target node.</summary>
    public string ToPort { get; set; } = "";
}
