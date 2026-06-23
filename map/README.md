# NetDaemon Project Map

> Navigation guide for the NetDaemon V5 codebase — for both humans and AI assistants.
>
> **What is NetDaemon?** An application daemon that lets you write Home Assistant
> home‑automation logic in C#. You write reactive automations against strongly‑typed,
> code‑generated entity/service classes; NetDaemon connects to Home Assistant over
> WebSocket, streams state changes, and dispatches your service calls.

This map is split into focused files. Start here, then jump to the area you need.

## How to use this map

- **New to the codebase?** Read [`01-architecture.md`](01-architecture.md) first — it explains
  the layering and the end‑to‑end bootstrap flow.
- **Looking for a specific subsystem?** Use the index table below.
- **AI assistants:** each subsystem file lists key types with their **file paths relative to repo
  root** so you can open the right file directly instead of searching.

## Index

| # | File | Subsystem | What lives there |
|---|------|-----------|------------------|
| — | [`01-architecture.md`](01-architecture.md) | **Architecture** | Layer diagram, dependency flow, bootstrap sequence, the host pipeline, DI scopes |
| 1 | [`02-client.md`](02-client.md) | **Client** (`src/Client`) | Low‑level Home Assistant WebSocket + REST client, transport, connection/reconnect, message models |
| 2 | [`03-hassmodel.md`](03-hassmodel.md) | **HassModel — core** (`src/HassModel/NetDaemon.HassModel`) | The reactive automation API: `IHaContext`, `Entity`, `StateChange`, Rx extensions, caches |
| 3 | [`04-codegen.md`](04-codegen.md) | **HassModel — CodeGenerator** (`…/NetDaemon.HassModel.CodeGenerator`) | Tool that generates strongly‑typed `Entities`/`Services` classes from live HA metadata |
| 4 | [`05-appmodel.md`](05-appmodel.md) | **AppModel** (`src/AppModel`) | App discovery, loading, configuration (YAML), Roslyn source compilation, per‑app DI scopes |
| 5 | [`06-runtime.md`](06-runtime.md) | **Runtime** (`src/Runtime`) | Orchestration & host lifecycle: bootstraps connection + apps, reconnection, app state sync |
| 6 | [`07-extensions.md`](07-extensions.md) | **Extensions** (`src/Extensions`) | Scheduling, TTS, MQTT Entity Manager, Logging |
| 7 | [`08-hosting-and-debug.md`](08-hosting-and-debug.md) | **Host & Debug** (`src/Host`, `src/debug`) | Default runnable host + local debug harnesses and sample apps |
| 8 | [`09-tests-and-infrastructure.md`](09-tests-and-infrastructure.md) | **Tests & Infra** (`tests/`, `.github/`, `Docker/`, build) | Unit/integration tests, CI, Docker images, dev container, build config |
| 9 | [`10-debugging.md`](10-debugging.md) | **Debugging w/o real HA** | Mock `IHaContext`, the stub HA WebSocket server, and real‑HA‑in‑Docker — when to use each |
| 10 | [`11-flows.md`](11-flows.md) | **Flows** (`src/Flows`) | Node‑RED‑style low‑code flow GUI + reactive engine: Abstractions, Engine, Nodes, Server (ASP.NET), Web (React) |

## One‑paragraph mental model

Your automation **apps** (AppModel) run against a strongly‑typed reactive façade
(**HassModel**), whose generated entity/service classes (**CodeGenerator**) sit on top of a
low‑level Home Assistant **Client**. The **Runtime** wires these together: it owns the
connection lifecycle, loads apps on connect, unloads them on disconnect, and keeps app
enable/disable state in sync with Home Assistant. **Extensions** add scheduling, TTS, MQTT and
logging. The **Host.Default** project is the shippable executable that composes all of the above;
the **debug** projects are local harnesses for development.

## Layer diagram (top depends on bottom)

```
            ┌─────────────────────────────────────────────┐
 User apps  │  [NetDaemonApp] classes  +  YAML config      │
            └─────────────────────────────────────────────┘
                              │ uses
            ┌─────────────────────────────────────────────┐
            │  AppModel   — discover / compile / DI apps    │
            ├─────────────────────────────────────────────┤
            │  Extensions — Scheduling · Tts · Mqtt · Log   │
            ├─────────────────────────────────────────────┤
            │  HassModel  — IHaContext, Entity, StateChange │
            │  (+ CodeGenerator emits typed Entities/Svcs)  │
            ├─────────────────────────────────────────────┤
            │  Client     — WebSocket + REST to HA          │
            └─────────────────────────────────────────────┘
                              │ orchestrated by
            ┌─────────────────────────────────────────────┐
            │  Runtime    — connection + app lifecycle      │
            └─────────────────────────────────────────────┘
                              │ hosted by
            ┌─────────────────────────────────────────────┐
            │  Host.Default / debug hosts (.NET Generic Host)│
            └─────────────────────────────────────────────┘
```

## Repo‑root quick reference

| Path | Purpose |
|------|---------|
| `NetDaemon.sln` | Solution; ~25 projects grouped into solution folders mirroring `src/` |
| `Directory.Build.props` | Shared build settings: `net10.0`, C# 14, nullable + implicit usings, NuGet metadata |
| `global.json` | Pins .NET SDK `10.0` (`rollForward: latestMinor`) |
| `src/Targets/Sourcelink.targets` | Source Link config for symbol/source debugging of packages |
| `Dockerfile`, `Dockerfile.AddOn`, `Docker/` | Container images (standalone + HA add‑on) — see file 8 |
| `.github/` | CI workflows, issue/PR templates, dependabot, problem matchers — see file 8 |
| `.devcontainer/`, `.linting/`, `.editorconfig` | Dev container, Roslynator rules, formatting — see file 8 |
| `README.md`, `DEV.md`, `CONTRIBUTING.md` | Project intro & contributor pointers |

> **Versioning:** packages use CalVer `YYYY.WW.PATCH`. **Maintainers:** @helto4real, @FrankBakkerNl.
> Official docs: <https://netdaemon.xyz/docs/>.
