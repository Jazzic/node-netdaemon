# 05 · AppModel — `src/AppModel`

Discovers, configures, compiles and instantiates **user automation apps**, giving each its own DI
scope. Two flavors of discovery: from **compiled assemblies** (apps shipped as a built project) and
from **source** (apps deployed as `.cs` files, compiled at runtime with Roslyn).

Projects:
- `NetDaemon.AppModel` — core model (discovery, config, factories, per‑app scope)
- `NetDaemon.AppModel.SourceDeployedApps` — Roslyn dynamic compilation
- `NetDaemon.AppModel.Tests`

## What a "user app" is

```csharp
[NetDaemonApp]                       // marks the class for discovery
public class MyApp
{
    public MyApp(Entities entities)  // typed entities injected (generated, see file 04)
    { /* subscribe to state changes, call services */ }
}
```

Apps can also be delegate‑based, and may implement `IAsyncInitializable` for async startup.

## Folder layout

```
src/AppModel/NetDaemon.AppModel/
├── Common/                              PUBLIC
│   ├── Attributes/
│   │   ├── NetDaemonAppAttribute.cs         [NetDaemonApp] (optional Id)
│   │   ├── FocusAttribute.cs                [Focus] — dev‑only: run only focused apps
│   │   └── ServiceCollectionExtensionAttribute.cs  mark static svc‑injection method for source apps
│   ├── Extensions/                          ServiceCollectionExtension.cs, config builder ext.
│   ├── Settings/                            AppConfigurationLocationSetting (config folder path)
│   ├── IAppModel.cs                         LoadNewApplicationContext(ct)
│   ├── IApplication.cs                      Id, State, SetStateAsync(state)
│   ├── IAppModelContext.cs                  container of running apps (IAsyncInitializable/Disposable)
│   ├── IAppStateManager.cs                  optional state persistence
│   ├── IAsyncInitializable.cs               InitializeAsync(ct)
│   ├── IConfig.cs                           typed config accessor
│   └── ApplicationState.cs                  enum Enabled/Disabled/Running/Error
└── Internal/                            IMPLEMENTATION
    ├── AppModel.cs                          IAppModel factory
    ├── Application.cs                       IApplication w/ state machine
    ├── AppModelContext.cs                   lifecycle container
    ├── FocusFilter.cs                       filters [Focus] apps (DOTNET_ENVIRONMENT=Development)
    ├── AppAssemblyProviders/                discover assemblies containing apps
    ├── AppFactories/                        IAppFactory · ClassAppFactory · FuncAppFactory
    ├── AppFactoryProviders/                 aggregate factories; AssemblyAppFactoryProvider scans [NetDaemonApp]
    ├── Config/                              AppConfig, ConfigurationBinder, Yaml/, ParameterDefaultValue
    └── Context/                             ApplicationContext (scope+init+dispose), ApplicationScope, AwaitableHelper
```

```
src/AppModel/NetDaemon.AppModel.SourceDeployedApps/
├── DynamicallyCompiledAppAssemblyProvider.cs   compile source → cached assembly
├── Compiler/
│   ├── ICompiler.cs · Compiler.cs              full Roslyn compilation pipeline
│   ├── SyntaxTreeResolver.cs                   find .cs files from config path
│   ├── CompileSettings.cs                      debug flag, paths
│   └── CollectableAssemblyLoadContext.cs       unloadable ALC (memory reclaim on reload)
└── ServiceCollectionExtension.cs               AddAppsFromSource()
```

## Key public types

| Type | File | Role |
|------|------|------|
| `[NetDaemonAppAttribute]` | `Common/Attributes/NetDaemonAppAttribute.cs` | Marks a discoverable app; optional custom `Id` |
| `[FocusAttribute]` | `Common/Attributes/FocusAttribute.cs` | Dev‑only: when present on any app, only focused apps run |
| `[ServiceCollectionExtensionAttribute]` | `Common/Attributes/ServiceCollectionExtensionAttribute.cs` | Static method to register extra services for source‑compiled apps |
| `IAppModel` | `Common/IAppModel.cs` | `LoadNewApplicationContext(ct)` — runs discovery → compile → instantiate. Called by Runtime on each connect |
| `IApplication` | `Common/IApplication.cs` | One app: `Id`, `State`, `SetStateAsync(state)` |
| `IAppModelContext` | `Common/IAppModelContext.cs` | Holds instantiated apps; `Applications`; async init/dispose |
| `IAppStateManager` | `Common/IAppStateManager.cs` | Optional persistent enable/disable state (implemented in **Runtime**, see [06](06-runtime.md)) |
| `IAppConfig<T>` / `IConfig` | `Common/IConfig.cs` | Binds a YAML section to a typed model |
| `ApplicationState` | `Common/ApplicationState.cs` | Enabled · Disabled · Running · Error |

## DI / entry points

In `Common/Extensions/ServiceCollectionExtension.cs`:
- `AddNetDaemonAppModel()` — core services (AppModel, AppModelContext, ConfigurationBinder, config mgmt, `AssemblyAppFactoryProvider`)
- `AddNetDaemonApp<T>()` / `AddNetDaemonApp(Type)` — register a single class app
- `AddNetDaemonApp(id, Delegate)` — register a single delegate app
- `AddAppsFromAssembly(Assembly)` — discover all `[NetDaemonApp]` types in an assembly

In `SourceDeployedApps/ServiceCollectionExtension.cs`:
- `AddAppsFromSource(useDebug)` — discover `.cs` apps, Roslyn‑compile them, then invoke any
  `[ServiceCollectionExtension]` methods found in the compiled assembly. **This is what `Host.Default` uses.**

## How loading works (per connection)

`IAppModel.LoadNewApplicationContext()` →
1. an `IAppAssemblyProvider` yields the assembly (static, or `DynamicallyCompiledAppAssemblyProvider`
   via Roslyn into a `CollectableAssemblyLoadContext`),
2. `AppFactoryProviders` enumerate `[NetDaemonApp]` types into `IAppFactory` instances,
3. each factory creates the app inside its **own `IServiceScope`** (`ApplicationContext`), binding YAML
   config and awaiting `IAsyncInitializable.InitializeAsync` if present,
4. the resulting `IAppModelContext` holds them all; disposing it unloads every app and (for source
   apps) unloads the ALC to reclaim memory.

## Design patterns

Factory (`IAppFactory` class/func variants) · strategy (`IAppAssemblyProvider`: static vs Roslyn) ·
scoped DI per app · configuration‑driven discovery + `[Focus]` dev filter · Roslyn runtime
compilation into a collectable `AssemblyLoadContext` · awaitable‑wrapping for sync/async constructors.

**Integrates with:** Runtime calls `LoadNewApplicationContext()` on connect and implements
`IAppStateManager` to sync app state with HA (see [06](06-runtime.md)).
