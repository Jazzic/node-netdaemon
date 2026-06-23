# 03 · HassModel (core) — `src/HassModel/NetDaemon.HassModel`

The **reactive, strongly‑typed automation API** — the surface your apps actually code against. It
turns the raw Client ([02](02-client.md)) into `IHaContext`, `Entity`, `StateChange` and a set of
`System.Reactive` extension methods. The typed `Entities`/`Services` classes your apps use are
**generated** by the CodeGenerator ([04](04-codegen.md)) on top of these base types.

> Sibling projects `NetDaemon.HassModel.CodeGenerator`, `.Integration`, `.Tests` are covered in
> [04](04-codegen.md) (codegen) and this file (Integration + tests pointer).

## Folder layout (key files)

```
src/HassModel/NetDaemon.HassModel/
├── IHaContext.cs                main interaction interface
├── HaContextExtensions.cs       StateChanges(), Filter<T>() event helpers
├── DependencyInjectionSetup.cs  AddScopedHaContext() / UseAppScopedHaContext()
├── Event.cs                     Event / Event<TData>
├── Context.cs                   Context (Id/ParentId/UserId)
├── IHaRegistry.cs               registry access (entities/devices/areas/floors/labels)
├── IHaRegistryNavigator.cs      area→device→entity / floor navigation (internal)
├── HaRegistry.cs                registry impl
├── ICacheManager.cs             cache priming
├── IEntityFactory.cs            entity instantiation
├── ObservableExtensions.cs      SubscribeAsync / SubscribeAsyncConcurrent / SubscribeSafe
├── StateObservableExtensions.cs WhenStateIsFor(), IgnoreOnComplete()
├── Entities/                    Entity, EntityState, StateChange, ServiceTarget, extensions
│   └── Core/IEntityCore.cs      minimal { HaContext, EntityId } interface
└── Internal/                    AppScopedHaContextProvider, EntityStateCache, RegistryCache,
                                 QueuedObservable, BackgroundTaskTracker, TriggerManager
```

## Core types

| Type | File | Role |
|------|------|------|
| `IHaContext` | `IHaContext.cs` | The hub. `GetState(id)`, `GetAllEntities()`, `Entity(id)`, `CallService(...)`, `CallServiceWithResponseAsync(...)`, `SendEvent(...)`, `Events` (`IObservable<Event>`), `StateAllChanges()` |
| `Entity` / `Entity<TAttributes>` / `Entity<TEntity,TEntityState,TAttributes>` | `Entities/Entity.cs` | Record wrapping `IHaContext` + `EntityId`. Exposes `State`, `Attributes`, `EntityState`, `Area`, `Registration`; methods `StateAllChanges()`, `StateChanges()`, `CallService(...)`. Generic form is **self‑referential** (`TEntity` = itself) for typed returns |
| `NumericEntity` (+ generics) | `Entities/` | Numeric‑valued entity variants |
| `IEntityCore` | `Entities/Core/IEntityCore.cs` | Minimal `{ IHaContext HaContext; string EntityId; }` for polymorphism |
| `EntityState` / `EntityState<TAttributes>` | `Entities/EntityState.cs` | Snapshot: `State`, `Attributes(Json)`, `LastChanged/Updated`, `Context` |
| `StateChange` / `StateChange<TEntity,TEntityState>` | `Entities/StateChange.cs` | `{ Entity, Old, New }`; JSON lazily deserialized |
| `ServiceTarget` | `Entities/ServiceTarget.cs` | Targets: `EntityIds`/`DeviceIds`/`AreaIds`/`FloorIds`/`LabelIds`; `FromEntity(...)` |
| `Event` / `Event<TData>` | `Event.cs` | `{ EventType, DataElement, Origin, TimeFired }`; `Data` lazily deserialized |
| `IHaRegistry` | `IHaRegistry.cs` | Registry collections + lookups (entity→device→area→floor→label) |

## The reactive extension methods (where the API "feels" reactive)

| Extension class | File | Highlights |
|-----------------|------|-----------|
| `HaContextExtensions` | `HaContextExtensions.cs` | `StateChanges()` (filters `StateAllChanges()` to actual state‑value changes), `Filter<T>(events, type)` |
| `EntityExtensions` | `Entities/EntityExtensions.cs` | `IsOn()`/`IsOff()`, `AsNumeric<T>()`, `WithAttributesAs<T>()`, `StateChangesWithCurrent()` (emits current state on subscribe via `Observable.Defer`), `CallService()` |
| `EnumerableEntityExtensions` | `Entities/EnumerableEntityExtensions.cs` | Merge streams of many entities; broadcast a service call to many |
| `ObservableExtensions` | `ObservableExtensions.cs` | `SubscribeAsync` (serialized), `SubscribeAsyncConcurrent(max)`, `SubscribeSafe` (logs, never unsubscribes on error) |
| `StateObservableExtensions` | `StateObservableExtensions.cs` | `WhenStateIsFor(predicate, timespan, scheduler)` (debounced state matching), `IgnoreOnComplete()` |

### How an automation reads

```csharp
motionSensor.StateChanges()
    .Where(e => e.New?.IsOn() ?? false)
    .Subscribe(_ => hallwayLight.TurnOn());          // TurnOn() is a generated extension → CallService
```

## Internals (`Internal/`)

| Type | Lifetime | Role |
|------|----------|------|
| `EntityStateCache` | **singleton** | Latest state per entity (`ConcurrentDictionary<id, Lazy<EntityState?>>`); subscribes to HA events; exposes `AllEvents` |
| `RegistryCache` | **singleton** | Cached HA registry (entities/devices/areas/floors/labels) |
| `AppScopedHaContextProvider` | **scoped (per app)** | The `IHaContext` impl; bridges the shared cache to one app and **unsubscribes on app disposal** via a `QueuedObservable` |
| `QueuedObservable<T>` | internal | Buffers events when no subscriber yet (no loss); auto‑unsubscribes from source on dispose |
| `BackgroundTaskTracker` | scoped | Tracks long‑running app tasks so shutdown waits for them |
| `TriggerManager` (`ITriggerManager`) | scoped | `RegisterTrigger(params)` → `IObservable<JsonElement>` for HA triggers (templates, time, …) |

## DI — `DependencyInjectionSetup.cs`

`AddScopedHaContext(services)` (host‑builder convenience: `UseAppScopedHaContext()`) registers:
- **Singleton:** `EntityStateCache`, `RegistryCache`
- **Scoped:** `HaRegistry`, `AppScopedHaContextProvider`, `BackgroundTaskTracker`, `TriggerManager`
- **Transient:** `ICacheManager`, `IHaContext` (→ provider), `IEntityFactory`

The **scoped** registrations are why each app's subscriptions can be cleanly torn down when that app
unloads — central to the per‑connection reload model (see [01](01-architecture.md)).

## NetDaemon.HassModel.Integration — `src/HassModel/NetDaemon.HassModel.Integration`

Extension methods bridging to the companion Home Assistant **NetDaemon integration**:
`IntegrationHaContextExtensions.cs` —

- `RegisterService<T>(name)` → `IObservable<T>`: calls `netdaemon.register_service`, then filters
  `call_service` events for that service and deserializes `service_data`. Use it to expose custom
  HA‑callable services from C#.
- `RegisterServiceCallBack<T>(name, callback)` — convenience wrapper.
- `SetEntityState(...)` — **obsolete**; prefer the MQTT Entity Manager ([07](07-extensions.md)).

> This assembly is force‑loaded in `Host.Default/Program.cs` so it's available to source‑deployed apps.

## Design patterns

Lazy JSON deserialization (`Lazy<T>` on `StateChange`/`Event`) · observable composition · scoped DI
for per‑app isolation · self‑referential generics for typed returns · safe/serialized subscriptions ·
queued observables to avoid event loss.

**Tests:** `src/HassModel/NetDaemon.HassModel.Tests` (also covers the CodeGenerator — see [04](04-codegen.md)).
