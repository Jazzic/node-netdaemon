namespace NetDaemon.Flows.Abstractions;

/// <summary>
/// Compiles inline C# "function node" snippets into a delegate. Implemented by the engine; node
/// authors resolve it from <see cref="INodeContext.Services"/>.
/// </summary>
public interface IFunctionNodeCompiler
{
    /// <summary>
    /// Compiles the snippet (the body of <c>FlowMessage? Run(FlowMessage msg)</c>) into a delegate.
    /// Implementations cache by snippet, so repeated calls with the same code are cheap.
    /// </summary>
    /// <param name="code">The snippet body.</param>
    Func<FlowMessage, FlowMessage?> Compile(string code);

    /// <summary>Unloads all cached compilations and reclaims memory.</summary>
    void Clear();
}
