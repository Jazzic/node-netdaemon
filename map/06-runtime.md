# 06 · Runtime — `src/Runtime`

The **orchestrator**. It owns the Home Assistant connection lifecycle, loads the AppModel on connect,
unloads it on disconnect, manages reconnection, and keeps each app's enable/disable state synced with
Home Assistant (via `input_boolean` helper entities). This is the glue between Client, HassModel and
AppModel.

Projects: `NetDaemon.Runtime`, `NetDaemon.Runtime.Tests`.

## Folder layout

```
src/Runtime/NetDaemon.Runtime/
├── Common/
│   ├── Extensions/
│   │   ├── ServiceCollectionExtensions.cs   AddNetDaemonRuntime(), ConfigureNetDaemonServices()
│   │   ├── HostBuilderExtensions.cs          UseNetDaemonRuntime(), UseNetDaemonAppSettings()
│   │   └── ServiceBuilderExtensions.cs
│   ├── INetDaemonRuntime.cs                  PUBLIC: WaitForInitializationAsync()
│   └── IRuntime.cs                           internal: Start(ct), IAsyncDisposable
└── Internal/
    ├── NetDaemonRuntime.cs                   core orchestrator (IRuntime + INetDaemonRuntime)
    ├── RuntimeService.cs                     BackgroundService wrapper for the .NET host
    ├── AppStateManager.cs                    implements IAppStateManager; app state ↔ HA
    ├── AppStateRepository.cs                 CRUD over HA input_boolean helper entities
    ├── IAppStateRepository.cs                GetOrCreate / Update / RemoveNotUsed
    ├── IHandleHomeAssistantAppStateUpdates.cs subscribe to state_changed for app toggles
    └── EntityMapperHelper.cs                 app id ⇄ input_boolean.netdaemon_<app_id>
```

## Key types

| Type | File | Role |
|------|------|------|
| `INetDaemonRuntime` | `Common/INetDaemonRuntime.cs` | Public API: `WaitForInitializationAsync()` — await full startup (used by hosts/tests) |
| `IRuntime` (internal) | `Common/IRuntime.cs` | `Start(ct)` begins the connect loop; `IAsyncDisposable` |
| `NetDaemonRuntime` | `Internal/NetDaemonRuntime.cs` | The orchestrator (see flow below) |
| `RuntimeService` | `Internal/RuntimeService.cs` | `BackgroundService`: calls `runtime.Start()` on host start, `DisposeAsync()` on stop |
| `AppStateManager` | `Internal/AppStateManager.cs` | Implements `IAppStateManager`; on HA `state_changed` for an app's toggle, calls `app.SetStateAsync(Enabled/Disabled)` |
| `AppStateRepository` | `Internal/AppStateRepository.cs` | Auto‑creates/updates `input_boolean.netdaemon_<app_id>` helpers for persistence |

## Lifecycle flow (the heart of NetDaemon)

```
Host start → RuntimeService.StartAsync() → NetDaemonRuntime.Start(ct):
   • subscribe IHomeAssistantRunner.OnConnect / OnDisconnect          (Client, file 02)
   • IHomeAssistantRunner.RunAsync()  → connect loop with backoff

OnConnect → OnHomeAssistantClientConnected():
   1. ICacheManager.InitializeAsync()              prime entity + registry caches (HassModel)
   2. IAppModel.LoadNewApplicationContext()         load/compile/instantiate apps (AppModel)
   3. IAppStateManager.InitializeAsync()            subscribe to HA toggles (if state mgr registered)
   4. _initializationTcs.TrySetResult()             unblock WaitForInitializationAsync()

OnDisconnect → OnHomeAssistantClientDisconnected():
   • dispose the app context (unload apps)
   • if Unauthorized → dispose the runtime (avoid lock‑out / retry storm)
   • else → runner reconnects; apps reload on next OnConnect
```

So **app lifetime is bound to connection lifetime** — every reconnect is a clean reload.

## DI / entry points

`Common/Extensions/ServiceCollectionExtensions.cs`:
- `AddNetDaemonRuntime()` registers `RuntimeService` (hosted), `NetDaemonRuntime` (singleton, exposed
  as both `IRuntime` and `INetDaemonRuntime`), `AddHomeAssistantClient()`, `AddScopedHaContext()`,
  logging, and binds `HomeAssistantSettings` from the `"HomeAssistant"` config section.
- `ConfigureNetDaemonServices()` binds `AppConfigurationLocationSetting` from the `"NetDaemon"` section.

`Common/Extensions/HostBuilderExtensions.cs`:
- `UseNetDaemonRuntime()` — calls `AddNetDaemonRuntime()` in `ConfigureServices`.
- `UseNetDaemonAppSettings()` — loads `appsettings.json` + YAML config files into configuration and
  calls `ConfigureNetDaemonServices()`.

> `AddNetDaemonStateManager()` (which wires `AppStateManager`/`IAppStateManager`) is a separate opt‑in
> registration — `Host.Default` adds it explicitly. Without it, apps still load but their enable/disable
> state is not persisted to Home Assistant.

## Design patterns

Observer (Rx subscriptions to `OnConnect`/`OnDisconnect`) · `BackgroundService` host integration ·
scoped per‑connection app loading · `TaskCompletionSource` gate for initialization · reactive state
sync to HA `input_boolean` entities · graceful degradation (state manager optional).
