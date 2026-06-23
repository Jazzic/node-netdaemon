# 01 · Architecture & Bootstrap

How the pieces fit together and how a NetDaemon process starts up. Read this before diving into
individual subsystem files.

## The layers

| Layer | Project(s) | Responsibility | Map file |
|-------|-----------|----------------|----------|
| **Client** | `NetDaemon.Client` | Raw WebSocket + REST connection to Home Assistant; commands, events, reconnection | [02](02-client.md) |
| **HassModel** | `NetDaemon.HassModel` | Reactive, strongly‑typed façade: `IHaContext`, `Entity`, `StateChange`, state cache, registry | [03](03-hassmodel.md) |
| **CodeGenerator** | `NetDaemon.HassModel.CodeGenerator` | Generates typed `Entities`/`Services` C# from live HA metadata (build/dev‑time tool) | [04](04-codegen.md) |
| **AppModel** | `NetDaemon.AppModel` (+ `.SourceDeployedApps`) | Discover, configure (YAML), compile (Roslyn) and instantiate user apps with per‑app DI scopes | [05](05-appmodel.md) |
| **Runtime** | `NetDaemon.Runtime` | Orchestrator: owns connection lifecycle, loads/unloads apps, syncs app state with HA | [06](06-runtime.md) |
| **Extensions** | `NetDaemon.Extensions.*` | Scheduling, TTS, MQTT entity manager, logging | [07](07-extensions.md) |
| **Host** | `NetDaemon.Host.Default` | Shippable executable composing everything via the .NET Generic Host | [08](08-hosting-and-debug.md) |

**Dependency direction:** higher layers depend on lower ones. AppModel and HassModel both build on
Client. Runtime depends on AppModel + HassModel + Client. Host depends on everything.

## The composition root

The single best file to understand wiring is the default host entry point:

**`src/Host/NetDaemon.Host.Default/Program.cs`**

```csharp
await Host.CreateDefaultBuilder(args)
    .UseNetDaemonAppSettings()              // load appsettings.json + YAML config
    .UseNetDaemonDefaultLogging()           // Serilog                       (Extensions.Logging)
    .UseNetDaemonRuntime()                  // connection + app lifecycle    (Runtime)
    .UseNetDaemonTextToSpeech()             // TTS                           (Extensions.Tts)
    .UseNetDaemonMqttEntityManagement()     // MQTT entities                 (Extensions.MqttEntityManager)
    .ConfigureServices((_, services) => services
        .AddAppsFromSource()                // discover + Roslyn‑compile apps (AppModel.SourceDeployedApps)
        .AddNetDaemonStateManager()         // app enable/disable ↔ HA        (Runtime)
        .AddNetDaemonScheduler())           // cron / sun scheduling          (Extensions.Scheduling)
    .Build()
    .RunAsync();
```

Note the assembly pre‑load at the top of `Program.cs`: it force‑loads
`NetDaemon.HassModel.Integration` so its types are available to source‑deployed (dynamically
compiled) apps.

### `Use…` vs `Add…` naming convention

- `Use*` = `IHostBuilder` extension (host‑builder level wiring, often config + services).
- `Add*` = `IServiceCollection` extension (service registration only).

A reverse index of every registration method lives at the bottom of this file.

## Startup sequence (runtime flow)

```
Host starts
  └─ RuntimeService (BackgroundService)  ── src/Runtime/.../Internal/RuntimeService.cs
       └─ NetDaemonRuntime.Start()       ── src/Runtime/.../Internal/NetDaemonRuntime.cs
            ├─ subscribe IHomeAssistantRunner.OnConnect / OnDisconnect   (Client)
            └─ IHomeAssistantRunner.RunAsync()  → connect loop w/ backoff (Client)

On CONNECT  → NetDaemonRuntime.OnHomeAssistantClientConnected():
   1. ICacheManager.InitializeAsync()           prime entity + registry caches (HassModel)
   2. IAppModel.LoadNewApplicationContext()      discover/compile/instantiate apps (AppModel)
   3. IAppStateManager.InitializeAsync()         subscribe to HA state_changed for app toggles (Runtime)
   4. signal WaitForInitializationAsync() callers

On DISCONNECT → dispose the app context (unload apps).
   • Unauthorized → dispose the whole runtime (avoid lock‑out / retry storm).
   • Other reasons → runner reconnects, apps reload on next connect.
```

So **apps are loaded per connection**: every (re)connect builds a fresh `IAppModelContext`, and
every disconnect tears it down. This is what makes hot state recovery and config reloads clean.

## Dependency‑injection scopes

NetDaemon uses three DI lifetimes deliberately:

- **Singletons** shared across all apps: the connection client/runner, `EntityStateCache`,
  `RegistryCache`. State and registry are cached once and shared.
- **Per‑app scope:** each app gets its own `IServiceScope`. Within it, `IHaContext`
  (`AppScopedHaContextProvider`) is scoped so that each app's event subscriptions can be
  unsubscribed independently when that app is unloaded. See
  `src/HassModel/NetDaemon.HassModel/DependencyInjectionSetup.cs` and AppModel's
  `ApplicationContext` ([05](05-appmodel.md)).
- **Transient:** factories and lightweight helpers (`IEntityFactory`, `ICacheManager`).

## Reverse index — registration methods → where defined

| Method | Kind | Defined in |
|--------|------|-----------|
| `AddHomeAssistantClient()` | services | `src/Client/NetDaemon.HassClient/Common/Extensions/ServiceCollectionExtension.cs` |
| `AddScopedHaContext()` / `UseAppScopedHaContext()` | services / host | `src/HassModel/NetDaemon.HassModel/DependencyInjectionSetup.cs` |
| `AddNetDaemonStateManager()` | services | `src/Runtime/NetDaemon.Runtime/Common/Extensions/` |
| `AddNetDaemonRuntime()` / `UseNetDaemonRuntime()` | services / host | `src/Runtime/NetDaemon.Runtime/Common/Extensions/` |
| `UseNetDaemonAppSettings()` | host | `src/Runtime/NetDaemon.Runtime/Common/Extensions/HostBuilderExtensions.cs` |
| `AddNetDaemonAppModel()`, `AddNetDaemonApp<T>()`, `AddAppsFromAssembly()` | services | `src/AppModel/NetDaemon.AppModel/Common/Extensions/ServiceCollectionExtension.cs` |
| `AddAppsFromSource()` | services | `src/AppModel/NetDaemon.AppModel.SourceDeployedApps/ServiceCollectionExtension.cs` |
| `AddNetDaemonScheduler()`, `AddSunEventScheduler()` | services | `src/Extensions/NetDaemon.Extensions.Scheduling/DependencyInjectionSetup.cs` |
| `AddNetDaemonTextToSpeech()` / `UseNetDaemonTextToSpeech()` | services / host | `src/Extensions/NetDaemon.Extensions.Tts/` |
| `AddNetDaemonMqttEntityManagement()` / `UseNetDaemonMqttEntityManagement()` | services / host | `src/Extensions/NetDaemon.Extensions.MqttEntityManager/DependencyInjectionSetup.cs` |
| `AddNetDaemonDefaultLogging()` / `UseNetDaemonDefaultLogging()` | services / host | `src/Extensions/NetDaemon.Extensions.Logging/Common/ServiceCollectionExtensions.cs` |
| `AddNetDaemonStateManager()` registers `IAppStateManager` | services | `src/Runtime/NetDaemon.Runtime/` |
