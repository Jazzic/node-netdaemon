# Authoring NetDaemon Flow nodes

Third-party node packs reference **only** `NetDaemon.Flows.Abstractions`. The engine discovers
`[FlowNode]` types by reflection across loaded assemblies, so a node pack is just a class library.

## A minimal node

```csharp
using System.Reactive.Linq;
using NetDaemon.Flows.Abstractions;

public sealed class GreetConfig
{
    [NodeConfigField(Label = "Prefix")]
    public string Prefix { get; init; } = "Hello, ";
}

[FlowNode("my.greet", Category = "custom", DisplayName = "Greet", Color = "#b3e5fc")]
[FlowNodeConfig(typeof(GreetConfig))]
[InputPort("in")]
[OutputPort("out")]
public sealed class GreetNode : IFlowNode
{
    public IReadOnlyList<IObservable<FlowMessage>> Build(
        INodeContext context, IReadOnlyList<IObservable<FlowMessage>> inputs)
    {
        var cfg = context.GetConfig<GreetConfig>();
        return [inputs[0].Select(m => m.WithPayload(cfg.Prefix + m.Payload))];
    }
}
```

## Key contracts (all in `NetDaemon.Flows.Abstractions`)

- `[FlowNode(type, …)]` — stable `type` id + palette metadata (category, display name, color, icon).
- `[InputPort(id)]` / `[OutputPort(id)]` — declared ports, in order. The order of returned observables
  must match the declared output ports.
- `[FlowNodeConfig(typeof(TConfig))]` + `[NodeConfigField(...)]` — describes the editor property panel
  (control type: text, number, toggle, select, entity-picker, service-picker, code-editor).
- `IFlowNode.Build` — transform inputs to outputs (Rx). `IFlowSourceNode.Produce` — trigger nodes that
  produce messages with no inputs.
- `INodeContext` — `GetConfig<T>()`, `Services` (resolve `IHaContext`, scheduler, etc.), `Logger`,
  `SetStatus(...)`.

## Discovery

Make sure the runtime loads your assembly (reference it from the host, or register it). The server
passes the built-in `NetDaemon.Flows.Nodes` assembly explicitly via
`AddNetDaemonFlowsEngine(params Assembly[])`; do the same for extra packs if they would not otherwise
be loaded.

## Notes

- Side-effecting/sink nodes should still declare an output port (a pass-through) so the engine
  subscribes and "pumps" the pipeline.
- The inline **function** node (`flow.function`) compiles user C# at runtime — treat the editor as a
  trusted-admin tool and disable it for shared/multi-user setups if needed.
