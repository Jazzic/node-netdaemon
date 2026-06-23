# 11 · Flows — `src/Flows`

A Node-RED-style, low-code flow GUI and runtime layered **above** HassModel. Users build automations
visually in a browser; each flow is compiled into reactive subscriptions over `IHaContext` and run as a
first-class NetDaemon app. Launches in-process with the daemon (incl. Docker / HA add-on with ingress).

## Projects

| Project | Role |
|---------|------|
| `NetDaemon.Flows.Abstractions` | Node-author contracts: `IFlowNode`/`IFlowSourceNode`, `[FlowNode]`, port/config attributes, `FlowMessage`, `INodeContext`, `IFunctionNodeCompiler`. The only assembly 3rd-party node packs reference. |
| `NetDaemon.Flows.Engine` | Graph model (`FlowDefinition`/`NodeInstance`/`Wire`), reactive `FlowCompiler`, `FlowApp`/`FlowAppFactory`/`FlowAppFactoryProvider` (AppModel seam), `FileFlowStore`, `NodeRegistry`/`NodeManifestGenerator`, `FunctionNodeCompiler` (Roslyn), `FlowDiagnostics`/`FlowLogBuffer`, `FlowHost` (single-flow reload), `SubflowExpander`/`FileSubflowStore`. |
| `NetDaemon.Flows.Nodes` | Built-in nodes: `state-trigger`, `event-trigger`, `call-service`, `switch`, `change`, `delay`, `inject`, `debug`, `function`. |
| `NetDaemon.Flows.Server` | ASP.NET Core: REST API (`FlowsApiEndpoints`), SignalR (`FlowsHub` + `FlowDiagnosticsBroadcaster`), ingress middleware, static SPA hosting, `AddNetDaemonFlows()`/`UseNetDaemonFlows()`. |
| `NetDaemon.Flows.Web` | React + React Flow editor (Vite/TypeScript). Built `dist/` is served by the server as `wwwroot`. |
| `NetDaemon.Flows.Tests` | xUnit tests for the above (compiler on `TestScheduler`, integration through real `IAppModel`, `WebApplicationFactory`/TestServer API tests). |

## Integration seam (how flows run as apps)

`FlowAppFactoryProvider : IAppFactoryProvider` (DI singleton) yields one `FlowAppFactory` per enabled
flow. `AppModelContext.InitializeAsync` enumerates all `IAppFactoryProvider`s, so flows load exactly
like hand-written `[NetDaemonApp]` apps. Deploying calls `INetDaemonRuntime.ReloadAppsAsync` (added for
this) to rebuild apps without an HA reconnect; `FlowHost` offers fine-grained single-flow reload.

## Execution model

`FlowCompiler` turns the graph into Rx: each input port is a relay `Subject<FlowMessage>`; each node's
output observables are subscribed once (pumping the pipeline and routing to wired inputs). No dynamic
assemblies on the hot path — deploy/undeploy is just building/disposing a subscription tree. Roslyn is
used only for inline `function` nodes (hash-cached, collectible ALC).

## Host & Docker

`src/Host/NetDaemon.Host.Flows` (`Sdk.Web`) composes the daemon + `UseNetDaemonFlows()`.
`Dockerfile.Flows` builds the web (node stage) + publishes the host. `Docker/flows-addon/config.yaml`
is a sample HA add-on (ingress on, port 5000). Node-pack authoring: see `src/Flows/NODES.md`.
