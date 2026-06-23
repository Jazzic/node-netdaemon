# 10 · Debugging without a real Home Assistant

How to run/exercise NetDaemon when you don't want to point it at a live Home Assistant. There are
three approaches, at different layers. Pick by *what* you're debugging.

| You want to debug… | Use | Needs a server? | Fidelity |
|--------------------|-----|-----------------|----------|
| Your **automation logic** (an app's reactions) | Mock `IHaContext` (option 1) | No | App‑level |
| The **client / transport / protocol** | Stub HA WebSocket server (option 2) | Yes (in‑process) | Protocol, canned data |
| **End‑to‑end** behavior | Real HA in Docker (option 3) | Yes (container) | Full |

> TL;DR: for "does my automation react correctly?" use **option 1** — it needs no server at all and is
> the recommended path. A working stub HA *server* exists (**option 2**) but it's a canned **test
> fixture**, not a turnkey simulator. For realistic behavior the project expects a **real HA in Docker**.

---

## Option 1 — Mock `IHaContext` (app‑level, no server)

The normal, lightweight way to test/debug **automations**. You don't stub Home Assistant at all — you
stub the façade your apps depend on ([`IHaContext`](03-hassmodel.md)) and drive it with reactive
subjects.

**Reference:** `src/HassModel/NetDaemon.HassModel.Tests/TestHelpers/HassClient/HaContextMock.cs`

```csharp
internal sealed class HaContextMock : Mock<IHaContext>
{
    public HaContextMock()
    {
        Setup(m => m.StateAllChanges()).Returns(StateAllChangeSubject);
        Setup(m => m.Events).Returns(EventsSubject);
    }
    public Subject<StateChange> StateAllChangeSubject { get; } = new();
    public Subject<Event>       EventsSubject         { get; } = new();
}
```

- Push `StateChange` through `StateAllChangeSubject` to simulate state changes; push `Event` through
  `EventsSubject` for events.
- Assert on `mock.Verify(m => m.CallService(...))` to confirm your app called the right service.
- No WebSocket, no Docker, no entity server. This is how `NetDaemon.HassModel.Tests` exercises reactive
  logic — see the tests under `src/HassModel/NetDaemon.HassModel.Tests/` for patterns.

**Use when:** writing or debugging the logic *inside* an app. **Limitation:** it does not exercise the
Client, codegen, runtime lifecycle, or real serialization.

### Running the mock‑based unit tests

The HassModel unit tests already run on this mock — they're plain **xUnit** tests (`xunit` +
`Microsoft.NET.Test.Sdk`), needing only the .NET 10 SDK (pinned in `global.json`). **No real HA, no
Docker, no network.** Run them with `dotnet test`:

```bash
# Whole HassModel unit-test project (these use the IHaContext mock)
dotnet test src/HassModel/NetDaemon.HassModel.Tests

# A single test / name pattern
dotnet test src/HassModel/NetDaemon.HassModel.Tests --filter "FullyQualifiedName~StateObservableExtensionsTest"
dotnet test src/HassModel/NetDaemon.HassModel.Tests --filter "DisplayName~WhenStateIsFor"

# Everything in the solution
dotnet test NetDaemon.sln
```

You can also run them from the VS / Rider / VS Code test explorer.

> Note: `dotnet test` runs the **existing** tests, which *happen to use* the mock. `HaContextMock` is
> not a runnable thing you launch — it's an `internal` helper *inside* the test project. To debug **your
> own** automation this way, add a test that news up the mock, constructs your app with it, drives the
> subjects, and verifies the service call:

```csharp
[Fact]
public void Turns_on_light_when_motion_detected()
{
    var ctx = new Mock<IHaContext>();
    var stateChanges = new Subject<StateChange>();
    ctx.Setup(m => m.StateAllChanges()).Returns(stateChanges);

    var app = new MyApp(ctx.Object);                       // construct the app under test

    stateChanges.OnNext(new StateChange(                   // simulate motion sensor → "on"
        new Entity(ctx.Object, "binary_sensor.motion"),
        new EntityState { State = "off" },
        new EntityState { State = "on" }));

    ctx.Verify(m => m.CallService("light", "turn_on",      // assert the service call
        It.IsAny<ServiceTarget>(), It.IsAny<object?>()), Times.Once);
}
```

For time‑based operators (`Throttle`, `WhenStateIsFor`, …) inject a `TestScheduler`
(`Microsoft.Reactive.Testing`) and `AdvanceBy(...)` instead of waiting on a real clock — see
`src/HassModel/NetDaemon.HassModel.Tests/StateObservableExtensionsTest.cs`.

---

## Option 2 — Stub HA WebSocket server (protocol‑level)

A genuine **fake Home Assistant server** exists for testing the Client layer.

**Reference:** `src/Client/NetDaemon.HassClient.Tests/Integration/HomeAssistantServerMock.cs`
(`HomeAssistantMock` + `HassMockStartup`), with canned responses in
`src/Client/NetDaemon.HassClient.Tests/Integration/Testdata/*.json`.

What it does:
- Spins an ASP.NET Core host exposing `/api/websocket` (+ a small REST endpoint) on `127.0.0.1:0`
  (random free port, read back from `ServerPort`).
- Performs the auth handshake — **hardcoded** token `ABCDEFGHIJKLMNOPQ` → `auth_ok`, anything else →
  `auth_notok`.
- Answers commands by **replaying canned JSON** (rewriting the message `id`): `get_states`,
  `get_services`, `get_config`, `call_service`, `ping`, `subscribe_events`, and the registry lists
  (`config/{area,device,entity,floor,label}_registry/list`).
- Has deliberate **test hooks** (not real HA messages): `fake_service_event`, `fake_return_error`,
  `fake_disconnect_test`.

How it's normally consumed: via the xUnit fixture `HomeAssistantServiceFixture` →
`IntegrationTestBase.GetConnectedClientContext()`, which builds a real `HomeAssistantClient` pointed at
the mock's port (see `src/Client/NetDaemon.HassClient.Tests/Integration/IntegrationTestBase.cs`).

**Caveats — it is a test fixture, not a runnable host:**
- It lives in a **test project**, not a packaged/runnable host. To use it for ad‑hoc debugging you'd
  start it from the fixture or **lift the class into a debug project**, then point a `DebugHost` at
  `127.0.0.1:<ServerPort>` with token `ABCDEFGHIJKLMNOPQ`.
- It's **canned, not interactive**: it returns fixed states/services/config from the `Testdata` JSON; it
  does not model a live registry you can mutate. Extending behavior means editing those JSON files and
  the `switch` in `HassMockStartup.ProcessWebsocket`.
- It targets the **Client/transport** layer — good for connection, auth, reconnection, serialization and
  protocol edge cases; not a home‑automation simulator.

**Use when:** debugging the Client, transport pipeline, reconnection, or message handling. See
[02 · Client](02-client.md).

---

## Option 3 — Real Home Assistant in Docker (end‑to‑end)

For full‑fidelity debugging the project uses an **actual** Home Assistant, not a stub.

- **Integration suite:** `tests/Integration/NetDaemon.Tests.Integration` uses **Testcontainers** to spin
  HA (stable & beta) in Docker; HA fixture config lives in `tests/Integration/HA` (port 8124). See
  [09 · Tests & Infrastructure](09-tests-and-infrastructure.md).
- **Manual:** the `DebugHost` / `DebugMinimalHost` projects ([08](08-hosting-and-debug.md)) connect to a
  real HA via `appsettings.json` (`HomeAssistant` section: host/port/ssl/token). **There is no built‑in
  "stub mode" toggle in the host** — point it at a real instance (or at the option‑2 stub if you've made
  it runnable).

**Use when:** verifying real entity/service behavior, codegen against your actual entities, or the full
runtime lifecycle ([06 · Runtime](06-runtime.md)).

---

## Quick decision guide

```
Debugging app logic / reactions?          → Option 1 (mock IHaContext)        no server
Debugging the Client / protocol / reconnect? → Option 2 (HomeAssistantMock)   in‑process stub (test fixture)
Need realistic entities & services?       → Option 3 (real HA in Docker)      container
```
