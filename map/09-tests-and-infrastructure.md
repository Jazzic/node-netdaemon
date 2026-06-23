# 09 · Tests & Infrastructure

Test projects, CI, container images, dev environment and build configuration.

## Tests

Framework: **xUnit** + **FluentAssertions**; coverage published to Coveralls/Codecov. Time‑dependent
tests use `Microsoft.Extensions.TimeProvider.Testing`.

### Unit tests (one per subsystem, under `src/`)

| Project | Covers |
|---------|--------|
| `src/Client/NetDaemon.HassClient.Tests` | WebSocket client, transport pipeline, JSON converters, command/response, runner reconnection, mock‑server integration |
| `src/HassModel/NetDaemon.HassModel.Tests` | `IHaContext`/`Entity`/`StateChange`, reactive extensions, **and the CodeGenerator** (fixtures in `CodeGenerator/TestFiles/RawVersions` & `SubstitutedVersions`) |
| `src/AppModel/NetDaemon.AppModel.Tests` | App discovery, class/func factories, assembly providers, config binding, Roslyn source compilation |
| `src/Runtime/NetDaemon.Runtime.Tests` | Runtime orchestration, connect/disconnect lifecycle, app state sync |
| `src/Extensions/NetDaemon.Extensions.Scheduling.Tests` | Cron scheduling, timers, sun‑event calculations |

> MQTT Entity Manager tests live under `src/Client/NetDaemon.HassClient.Tests/ExtensionsTest/MqttEntityManagerTests/`,
> not in a separate project. Scheduling is the only Extensions project with its own dedicated `*.Tests` project.

### Integration tests — `tests/Integration`

| Path | Purpose |
|------|---------|
| `tests/Integration/NetDaemon.Tests.Integration` | End‑to‑end tests against a **live Home Assistant** (stable & beta). Uses **Testcontainers** to spin HA in Docker; exercises full app runtime, state sync, codegen |
| `tests/Integration/HA` | Docker‑hosted HA test instance config (port 8124): automations, scripts, scenes, groups, secrets — the fixture the integration suite runs against |

### Running tests

```bash
dotnet test src/HassModel/NetDaemon.HassModel.Tests
dotnet test src/Client/NetDaemon.HassClient.Tests
dotnet test src/AppModel/NetDaemon.AppModel.Tests
dotnet test src/Runtime/NetDaemon.Runtime.Tests
dotnet test src/Extensions/NetDaemon.Extensions.Scheduling.Tests
dotnet test tests/Integration/NetDaemon.Tests.Integration     # needs Docker
```

## CI/CD — `.github/`

| File / dir | Purpose |
|------------|---------|
| `workflows/ci_build.yml` | Main CI: build + all unit tests + integration tests (stable/beta HA) + coverage |
| `workflows/ci_analyze.yml` | Static analysis |
| `workflows/push_docker_*.yml`, `tags_docker.yml`, `test_docker.yml` | Build/publish/validate Docker images (manual, prerelease, add‑on, tags) |
| `workflows/push_nuget_prerelease.yml`, `tags_nuget.yml` | NuGet publishing |
| `workflows/check_pr_label.yml`, `release_drafter.yml`, `stale.yml` | PR/release automation |
| `workflows/common/set_netdaemon_version.yml` | Shared CalVer version step |
| `matchers/dotnet.json` | Problem matcher mapping .NET build errors to GitHub annotations |
| `dependabot.yml`, `ISSUE_TEMPLATE/`, `PULL_REQUEST_TEMPLATE.md`, `copilot-instructions.md` | Repo hygiene, templates, AI‑assistant guidance |

## Containers — `Dockerfile`, `Dockerfile.AddOn`, `Docker/`

| File | Purpose |
|------|---------|
| `Dockerfile` | Multi‑stage build of `Host.Default`; runs on the `netdaemon_base:10` image |
| `Dockerfile.AddOn` | Home Assistant **add‑on** variant; runs on `netdaemon_addonbase:10` |
| `Docker/rootfs/` | **s6‑overlay** service definitions for process supervision inside the containers |

## Dev environment & build config

| Path | Purpose |
|------|---------|
| `.devcontainer/` | VS Code dev container (`devcontainer.json` + `Dockerfile` + setup scripts) |
| `.linting/roslynator.ruleset`, `.linting/roslynator.config` | Roslynator analyzer rules |
| `.editorconfig` | Formatting / style; enforced in CI (warnings → errors) |
| `Directory.Build.props` | Shared MSBuild settings: `net10.0`, **C# 14**, nullable + implicit usings, full analyzers (`AnalysisMode=All`), NuGet metadata |
| `global.json` | Pins .NET SDK `10.0` (`rollForward: latestMinor`) |
| `src/Targets/Sourcelink.targets` | Source Link for source‑level debugging of published symbols |
| `codecov.yaml` | Coverage reporting config |
| `NetDaemon.sln` | Solution; ~25 projects in solution folders mirroring `src/` |

## Conventions worth knowing

- **Nullability + implicit usings** are on everywhere; analyzers run at `AnalysisMode=All` and **CI treats
  warnings as errors** — keep the build clean.
- **CalVer** package versioning `YYYY.WW.PATCH`.
- Follow `.editorconfig`; Roslynator adds extra rules. Keep changes minimal and add/adjust tests.
