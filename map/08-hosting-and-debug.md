# 08 · Hosting & Debug — `src/Host`, `src/debug`

## Host.Default — `src/Host/NetDaemon.Host.Default`

The **shippable executable** — the default NetDaemon process that end users run (and the basis of the
Docker images, see [09](09-tests-and-infrastructure.md)). A single `Program.cs` composes every
subsystem via the .NET Generic Host.

- **Entry point:** `src/Host/NetDaemon.Host.Default/Program.cs` (the composition root — annotated walk‑through
  in [01 · Architecture](01-architecture.md)).
- Wires: app settings + YAML (`UseNetDaemonAppSettings`), Serilog (`UseNetDaemonDefaultLogging`),
  Runtime (`UseNetDaemonRuntime`), TTS, MQTT, plus `AddAppsFromSource` + `AddNetDaemonStateManager` +
  `AddNetDaemonScheduler`.
- Force‑loads `NetDaemon.HassModel.Integration` so source‑deployed apps can use it.
- This is the project the production `Dockerfile` builds and runs.

## Debug harnesses & samples — `src/debug`

Local development/debugging projects. **Not shipped** — they exist to run and step through NetDaemon
against a real or test Home Assistant. Pick the one matching what you're debugging.

| Project | Type | Use it to… |
|---------|------|-----------|
| `DebugHost` | console | Run the full host (all extensions) against a real HA, loading apps from an `apps/` folder. The main everyday debug harness |
| `DebugMinimalHost` | console | Run a stripped‑down host — minimal runtime, fewer extensions — to isolate core behavior |
| `DebugWebHost` | ASP.NET Core (`Sdk.Web`) | Exercise web‑hosting scenarios (NetDaemon inside a web host) |
| `MyLibrary` | library | Shared sample code referenced by sample apps; references `NetDaemon.HassModel` |
| `MyNDApp` | console | Sample app demonstrating YAML‑configured automations; notably builds against **released NuGet packages** rather than project references, to test the packaged experience |

> When reproducing a bug, prefer `DebugHost` (or `DebugMinimalHost` for core‑only issues). `MyNDApp` is
> the right place to verify behavior as consumers experience it through published packages.

## Where to start reading for a given goal

| Goal | Start at |
|------|----------|
| Understand startup wiring | `src/Host/NetDaemon.Host.Default/Program.cs` → [01](01-architecture.md) |
| Reproduce / debug a runtime issue | `src/debug/DebugHost` → [06](06-runtime.md) |
| Debug the raw HA protocol | `src/Client/NetDaemon.HassClient.Debug` → [02](02-client.md) |
| See the consumer (packaged) experience | `src/debug/MyNDApp` |
| Debug **without a real Home Assistant** | [10 · Debugging without a real HA](10-debugging.md) |

> Note: these debug hosts connect to a **real** Home Assistant via `appsettings.json` — there is no
> built‑in stub‑HA mode. For mocking/stubbing options, see [10 · Debugging](10-debugging.md).
