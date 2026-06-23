using System.Reactive.Linq;
using Microsoft.Extensions.DependencyInjection;
using NetDaemon.Flows.Abstractions;

namespace NetDaemon.Flows.Nodes;

/// <summary>Configuration for <see cref="FunctionNode"/>.</summary>
public sealed class FunctionConfig
{
    /// <summary>
    /// The inline C# body of <c>FlowMessage? Run(FlowMessage msg)</c>. Return a message to pass on, or
    /// <c>null</c> to drop it.
    /// </summary>
    [NodeConfigField(Label = "Code", Control = NodeControl.CodeEditor,
        Description = "C# body of: FlowMessage? Run(FlowMessage msg)")]
    public string? Code { get; init; }
}

/// <summary>
/// Runs a user-authored inline C# snippet for every message. The snippet is compiled at deploy time
/// (errors surface to the editor) and cached.
/// </summary>
[FlowNode("flow.function",
    Category = "function",
    DisplayName = "Function",
    Color = "#fdd0a2",
    Icon = "code",
    Description = "Runs inline C#")]
[FlowNodeConfig(typeof(FunctionConfig))]
[InputPort("in")]
[OutputPort("out")]
public sealed class FunctionNode : IFlowNode
{
    /// <inheritdoc />
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context,
        IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(inputs);

        var config = context.GetConfig<FunctionConfig>();
        var compiler = context.Services.GetRequiredService<IFunctionNodeCompiler>();
        // Compiled here so compilation errors surface while the flow is being built/deployed.
        var run = compiler.Compile(string.IsNullOrWhiteSpace(config.Code) ? "return msg;" : config.Code);

        var stream = inputs[0]
            .Select(run)
            .Where(message => message is not null)
            .Select(message => message!);

        return [stream];
    }
}
