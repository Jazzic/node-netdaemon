# 02 · Client — `src/Client`

The **low‑level Home Assistant client**: a production‑grade WebSocket + REST library. It knows
nothing about entities or automations — it speaks the raw HA API (commands, events, states,
services) and handles connection, auth, reconnection and message routing. Everything else builds
on top of it.

Projects:
- `NetDaemon.HassClient` (`NetDaemon.Client.csproj`) — the library
- `NetDaemon.HassClient.Debug` — console harness for poking the client manually
- `NetDaemon.HassClient.Tests` — unit + mock‑server integration tests

## Folder layout

```
src/Client/NetDaemon.HassClient/
├── Common/                       PUBLIC API surface
│   ├── IHomeAssistantClient.cs        factory → connections
│   ├── IHomeAssistantConnection.cs    an active connection (commands + events)
│   ├── IHomeAssistantRunner.cs        reconnect manager; OnConnect/OnDisconnect
│   ├── IHomeAssistantApiManager.cs    REST API access
│   ├── Exceptions/                    connection & API exceptions
│   ├── Extensions/                    ServiceCollectionExtension.cs (DI)
│   ├── HomeAssistant/
│   │   ├── Extensions/                helper methods on a connection (GetStates, CallService…)
│   │   └── Model/                     ~25 public DTOs (HassState, HassEvent, HassConfig, registries…)
│   └── Settings/                      HomeAssistantSettings (host/port/ssl/token/path)
└── Internal/                     IMPLEMENTATION (hidden behind interfaces)
    ├── HomeAssistantClient.cs         handshake, auth, version check
    ├── HomeAssistantConnection.cs     message routing, command/response pairing, event subjects
    ├── HomeAssistantRunner.cs         reconnect loop w/ progressive backoff (→ ~80s)
    ├── HomeAssistantApiManager.cs     HTTP client w/ auth headers
    ├── HomeAssistant/Commands/        outgoing WebSocket command messages
    ├── HomeAssistant/Messages/        incoming message handlers
    ├── Net/                           WebSocket transport (pipeline, client, factory)
    ├── Json/                          custom System.Text.Json converters
    └── Helpers/                       ResultMessageHandler, AsyncLazy, ProgressiveTimeout, VersionHelper
```

## Public API (namespace `NetDaemon.Client`)

| Type | File | Role |
|------|------|------|
| `IHomeAssistantClient` | `Common/IHomeAssistantClient.cs` | Entry point; **creates** connections |
| `IHomeAssistantRunner` | `Common/IHomeAssistantRunner.cs` | **Maintains** a connection with auto‑reconnect; exposes `OnConnect`/`OnDisconnect` observables and `CurrentConnection` |
| `IHomeAssistantConnection` | `Common/IHomeAssistantConnection.cs` | Send commands, subscribe to events on a live connection |
| `IHomeAssistantApiManager` | `Common/IHomeAssistantApiManager.cs` | REST calls (`GetApiCall`/`PostApiCall`) |
| `HomeAssistantSettings` | `Common/Settings/` | Config: host, port, ssl, token, websocket path, supervisor mode, cert bypass |
| `DisconnectReason` | `Common/` | enum: Client, Remote, NotReady, Unauthorized, Error |

### Typical usage

```csharp
runner.OnConnect.Subscribe(conn => { /* connected */ });
runner.OnDisconnect.Subscribe(reason => { /* dropped */ });
await runner.RunAsync(host, port, ssl, token, timeout, ct);   // keeps reconnecting

var conn   = runner.CurrentConnection!;
var states = await conn.GetStatesAsync(ct);
var events = await conn.SubscribeToHomeAssistantEventsAsync(null, ct);  // IObservable
await conn.CallServiceAsync("light", "turn_on", data, target, ct);
```

## Message models — `Common/HomeAssistant/Model/`

`CommandMessage` (base for outgoing, carries `Id`/`Type`) · `HassMessage` (response:
`Result`/`Success`/`Error`/`Event`) · `HassEvent` · `HassState` · `HassConfig` · registry models
`HassArea`/`HassDevice`/`HassEntity`/`HassLabel`/`HassFloor` · payloads
`HassServiceResult`/`HassServiceEventData`/`HassStateChangedEventData` · `HassTarget`.

## Commands — `Internal/HomeAssistant/Commands/`

`SimpleCommand` (get_states/get_services) · `SubscribeEventCommand` / `UnsubscribeEventsCommand` ·
`CallServiceCommand` · `CallExecuteScriptCommand` · `SubscribeTriggerCommand` ·
`SupportedFeaturesCommand` (declares message‑coalescing support).

## Transport — `Internal/Net/`

`IWebSocketClient` / `WebSocketClientImpl` (wraps `ClientWebSocket`, optional cert bypass) ·
`WebSocketClientFactory` · `IWebSocketClientTransportPipeline` / `WebSocketTransportPipeline`
(JSON over `System.IO.Pipelines`; chunked multi‑frame reads; message coalescing).

## Design notes

- **Factory + interface‑hidden internals:** only `Common/` interfaces are public; all impls are `internal`.
- **Request/response pairing:** outgoing commands get incrementing IDs; incoming messages are routed
  back to the awaiting task by ID/type. `ResultMessageHandler` tracks fire‑and‑forget commands with
  timeouts + error logging.
- **Reactive:** `IObservable<T>` / `Subject<T>` for events and connection lifecycle.
- **Resilient reconnect:** progressive backoff up to ~80s; graceful close handshake; `IAsyncDisposable`
  cleanup that waits for pending background work.
- **Configuration‑driven:** `IOptions<HomeAssistantSettings>`; supports HA add‑on supervisor mode
  (`host = "supervisor"`).

## DI

`services.AddHomeAssistantClient()` (in `Common/Extensions/ServiceCollectionExtension.cs`) registers
the client, runner and API manager as singletons, the active connection as transient (from
`CurrentConnection`), plus the WebSocket/pipeline/connection factories and HTTP client.

**Consumed by:** HassModel ([03](03-hassmodel.md)), Runtime ([06](06-runtime.md)),
CodeGenerator ([04](04-codegen.md)), Extensions.Tts.
