# 07 · Extensions — `src/Extensions`

Optional, independently‑shippable capability packages. Each is opt‑in via a `Use…`/`Add…` registration
method and is built on the lower layers (Client / HassModel). None are required for a minimal NetDaemon
process, but `Host.Default` enables all of them.

| Extension | Project | Enable with | Key public type(s) |
|-----------|---------|-------------|--------------------|
| **Scheduling** | `NetDaemon.Extensions.Scheduling` | `AddNetDaemonScheduler()` / `AddSunEventScheduler(lat,lon)` | `INetDaemonScheduler`, `ISunEventScheduler`, `ISolarCalendar` |
| **TTS** | `NetDaemon.Extensions.Tts` | `AddNetDaemonTextToSpeech()` / `UseNetDaemonTextToSpeech()` | `ITextToSpeechService` |
| **MQTT Entity Manager** | `NetDaemon.Extensions.MqttEntityManager` | `AddNetDaemonMqttEntityManagement()` / `UseNetDaemonMqttEntityManagement()` | `IMqttEntityManager` |
| **Logging** | `NetDaemon.Extensions.Logging` | `AddNetDaemonDefaultLogging()` / `UseNetDaemonDefaultLogging()` | (config only — Serilog) |

## Scheduling — `src/Extensions/NetDaemon.Extensions.Scheduling`

Cron and time‑based scheduling, plus sun‑event (sunrise/sunset) scheduling.

- `INetDaemonScheduler` — `RunEvery`, `RunIn`, `RunAt`, `Now`.
- `ISunEventScheduler` — schedule relative to sun events; `ISolarCalendar` computes sunrise/sunset.
- DI: `DependencyInjectionSetup.cs` → `AddNetDaemonScheduler()`, `AddSunEventScheduler(latitude, longitude)`.
- Dependencies: **Cronos** (cron parsing), **System.Reactive**, **SolarCalculator**.
- Tests: `NetDaemon.Extensions.Scheduling.Tests` (cron expressions, timers, sun events) — uses
  `Microsoft.Extensions.TimeProvider.Testing` for deterministic time.

## TTS — `src/Extensions/NetDaemon.Extensions.Tts`

Text‑to‑speech playback through Home Assistant.

- `ITextToSpeechService` — `Speak(...)` to play TTS on HA media players.
- DI: `ServiceCollectionExtensions.cs` (`AddNetDaemonTextToSpeech()`) + `HostBuilderExtensions.cs`
  (`UseNetDaemonTextToSpeech()`).
- Built on `NetDaemon.Client` + `Microsoft.Extensions.Hosting`.

## MQTT Entity Manager — `src/Extensions/NetDaemon.Extensions.MqttEntityManager`

Create and manage Home Assistant entities **from C#** via the MQTT discovery protocol — the modern
replacement for the obsolete `SetEntityState` integration helper.

- `IMqttEntityManager` — `CreateAsync`, `RemoveAsync`, `SetStateAsync`, `SetAttributesAsync`,
  `SetAvailabilityAsync`, `PrepareCommandSubscriptionAsync`.
- Supporting interfaces: `IAssuredMqttConnection`, `IMessageSender`, `IMessageSubscriber`,
  `IMqttClientOptionsFactory`, `IMqttFactory`.
- DI: `DependencyInjectionSetup.cs` (`AddNetDaemonMqttEntityManagement()` /
  `UseNetDaemonMqttEntityManagement()`).
- Dependency: **MQTTnet**, System.Reactive.

## Logging — `src/Extensions/NetDaemon.Extensions.Logging`

Opinionated default **Serilog** configuration (console sink, sensible enrichers).

- No public service type — it's configuration only.
- DI: `Common/ServiceCollectionExtensions.cs` → `AddNetDaemonDefaultLogging()` /
  `UseNetDaemonDefaultLogging()`.
- Dependencies: **Serilog**, Serilog.AspNetCore, Serilog.Sinks.Console.

## Lifetime cheat‑sheet

| Service | Lifetime |
|---------|----------|
| `INetDaemonScheduler`, `ISunEventScheduler` | scoped |
| `ITextToSpeechService` | singleton |
| `IMqttEntityManager` | singleton |

See [01 · Architecture](01-architecture.md) for the full reverse index of registration methods.
