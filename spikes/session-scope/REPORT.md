# Spike: session scope

Status: spike, not for merge. Date: 2026-11-28.

## Result

| Path | Result | Evidence |
|---|---|---|
| A: same session | Works. Blazor needs no kernel change. The VSA event pipeline needs one change (see K1) | Playwright `e2e/two-tabs.js` (3 checks), test `PathA_the_event_reaches_the_handlers_of_the_same_scope` |
| B: other session | Works with changes: a session hub, a queue for each session, and one render after each delivery | Playwright `e2e/two-tabs.js` (7 checks, 3 tabs, burst of 10), 5 tests in `App/Tests/SessionScopeTests.cs` |
| Baseline (no Umpire) | Both paths work, 10 of 10 checks on the first run, 185 lines | `Baseline/e2e/two-tabs.js`. See "Baseline against Umpire" |

Recommendation: **adopt with changes**. See "Recommendation".

## The idea under test

| Statement | Spike result |
|---|---|
| A view is the state of a client session. A session is one DI scope | True for Blazor: the circuit scope is already the session. `LocalHost` and `ConsoleHost` make one scope for each operation, so each operation is a one-shot session |
| An operation of a session runs in the scope of the session | True for Blazor with no change: a presenter gets `IRequestSender` from the circuit scope, so the request handler runs in the circuit scope |
| An event reaches the handlers of the same scope directly. A presenter is a plain `IIntegrationEventHandler<T>` | True, after the pipeline selects these handlers (K1). `EventTally<TEvent>`, an open generic class, also works |
| Other sessions get the event as an "operation out", only if they subscribe | True with `SessionHub` (K3) |
| A session can open a short child scope | Possible, with friction: Microsoft DI has no child scope (K5) |

## Run it

```bash
export MSBUILDDISABLENODEREUSE=1
cd spikes/session-scope
dotnet build App/Tests/SessionNotes.Tests.csproj -p:SharedCompilationId=umpire-spike-session
dotnet test --project App/Tests/SessionNotes.Tests.csproj --no-build      # 6 tests, about 1 s
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5099 \
  dotnet artifacts~/bin/SessionNotes/debug/SessionNotes.dll &
node e2e/two-tabs.js                                                     # 10 checks
```

`ASPNETCORE_ENVIRONMENT=Development` is necessary. Without it, a run of the DLL gives an empty `blazor.web.js`, because the static web assets are off.

Last result:

```text
PASS  A: tab 1 shows its own note
PASS  A: tab 1 trace is event,response
PASS  A: tab 1 tally (EventTally<T>) is 1
PASS  B: tab 2 shows the note of tab 1
PASS  B: tab 2 tally is 1
PASS  B: tab 2 trace has no response
PASS  B: tab 1 shows the note of tab 2
PASS  B: tab 1 still works after tab 2 closed
PASS  B: tab 3 tally is 10
PASS  B: a new tab 3 gets a burst of 10 in order

Test run summary: Passed!  total: 6  failed: 0
```

## Parts of the spike

| File | Job |
|---|---|
| `App/Features/Notebook/` | One feature: `CreateNoteRequest` (publishes `NoteCreated`), `ListNotesRequest`, a module handler `NoteCreatedCount`, and `NotebookPresenter` |
| `App/Features/Notebook/Presenters/NotebookPresenter.cs` | A plain class: `ISessionHandler, IIntegrationEventHandler<NoteCreated>`. No `Presenter` base, no presenter pipeline, no `LiveScopes` |
| `App/Plugins/Sessions/Handlers/Events/ISessionHandler.cs` | `[AutoRegister]` marker. The session pipeline takes the classes that implement it |
| `App/Plugins/Sessions/Handlers/Events/EventTally.cs` | `EventTally<TEvent>`: any open generic handler in the scope |
| `App/Plugins/Sessions/Handlers/Events/OperationOut.cs` | The last handler of the session pipeline. It gives the event to `SessionHub` |
| `App/Plugins/Sessions/Infrastructure/Session.cs` | Scoped. Id, kind, services of the scope, dispatcher, queue, `Subscribe<T>()`, `InUnitAsync` |
| `App/Plugins/Sessions/Infrastructure/SessionSlot.cs` | Scoped. Makes the `Session` of a scope, or joins a unit scope to its parent session. Its end closes the session |
| `App/Plugins/Sessions/Infrastructure/SessionHub.cs` | Singleton. The subscriptions and the operation out |
| `App/Plugins/Sessions/Infrastructure/SessionCircuitHandler.cs` | Blazor `CircuitHandler`: marks the session as a circuit, closes it at the end of the circuit |
| `App/Plugins/Sessions/Views/SessionView.cs` | Component base: gives `InvokeAsync` to the session as its dispatcher, renders after each delivery |
| `App/Tests/` | `SessionTestHost : LocalHost` and `FakeCircuit` (a scope with a serial dispatcher and a random delay) |
| `e2e/two-tabs.js` | Playwright: three browser contexts, so three circuits |

The spike changes no framework code. All new code is in `spikes/session-scope/`.

## Path A: same session

Flow in a Blazor circuit:

```text
NotesPage.Add ── NotebookPresenter.CreateAsync ── IRequestSender (circuit scope)
  └─ CreateNoteHandler (circuit scope) ── PublishAsync(NoteCreated)
       1. event pipeline: NoteCreatedCount            (module handler, one time)
       2. session pipeline (inline, circuit scope):
            NotebookPresenter.HandleAsync              (the same instance as the page)
            EventTally<NoteCreated>.HandleAsync         (any handler)
            OperationOut<NoteCreated>                   (to SessionHub)
  └─ response ── NotebookPresenter trace: event, response
```

Facts:

- The page, the presenter, the request handler and the event handlers run in one scope and on the circuit synchronization context. No other thread touches the presenter.
- The event comes before the response (`trace = event,response`). It is the same order as the "idle scope" case of today, but now it is always the order.
- `HandlersOf` finds only `[AutoRegister]` types (`AppTypes.Registered`). The first run found no handler, and the event did not reach the presenter. The fix: `[AutoRegister]` on `ISessionHandler`. This was not clear from `docs/handler-pipeline.md`.

## Path B: other session

```text
OperationOut<NoteCreated> (origin session)
  └─ SessionHub.Out(event, from: origin)
       for each subscribed session, not the origin:
         session.EnqueueAsync(...)                       (does not wait)
           └─ dispatcher of the session (Blazor: ComponentBase.InvokeAsync)
                └─ session pipeline, without OperationOut, in the scope of that session
                └─ Session.Delivered ── SessionView renders one time
```

Facts:

- Tab 2 and tab 3 show the notes of tab 1. A tab that closes stops its subscription (`OnCircuitClosedAsync`, and the end of the scope).
- The module handler (`NoteCreatedCount`) runs one time, in the origin session only. A subscriber runs only its session handlers.
- The origin does not wait for the other sessions. The publish of tab 1 never runs code of tab 2.
- Three changes were necessary after the first run:

| Problem in the first run | Cause | Change |
|---|---|---|
| Tab 2 showed the note, but its tally stayed 0 | The presenter raised `Changed`, the view rendered, and then `EventTally` ran. No render after the last handler | `Session.Delivered`: one render after the full delivery |
| A burst could come out of order | One fire-and-forget task for each event | One queue for each session (`Session.EnqueueAsync`, a chain of tasks) |
| Half of a fast burst was lost in tab 1 | The test typed faster than the render of the input. Not a delivery fault | The test waits for each note in tab 1 |

## Kernel changes

The spike puts each change in a plugin. This table gives the change that the kernel needs if the idea is adopted.

### K1. The event pipeline selects plain handlers

Today the event pipeline takes the classes of `IntegrationEventHandler<>`, and the presenter pipeline takes the classes of `Presenter`. A plain `IIntegrationEventHandler<T>` gets nothing. The spike adds a second broadcast pipeline:

```csharp
services.AddPipeline(new PipelineBuilder<IntegrationEvent>()
    .HandlersOf(typeof(ISessionHandler))      // [AutoRegister] interface
    .CallsEventHandlers()
    .Handlers(typeof(OperationOut<>)));
```

In the kernel: replace the presenter pipeline (`AddPresenters`) with this pipeline. Select by `Presenter` (keep the base as the selector) or by a marker interface. See Q5.

### K2. Session = the scope

```csharp
services.AddScoped<SessionSlot>();
services.AddScoped(s => s.GetRequiredService<SessionSlot>().Resolve(s));   // Session
```

| Host | Session | Change |
|---|---|---|
| `WebHost`, Blazor | The circuit scope | None. Optional `CircuitHandler` for the kind and the close |
| `WebHost`, `/api` | The request scope (one-shot) | None |
| `LocalHost` | One scope for each `SendAsync` (`LocalHost.cs` lines 38 and 49) | None for one-shot. For a long session: a new `host.OpenSession()` that returns the scope and its `Session`. The test host does `Root.CreateAsyncScope()` |
| `ConsoleHost` | One scope for the one operation (`ConsoleHost.cs` line 80) | None: a CLI call is a one-shot session |
| Unity | One scope for each screen | The shell makes the scope and sets the dispatcher (main thread) |

Proposed `LocalHost` addition (not in the spike):

```csharp
public HostSession OpenSession() {
    var provider = Begin(null);
    var scope = provider.CreateAsyncScope();
    return new HostSession(scope, End);       // SendAsync goes to the hub of this scope
}
```

### K3. Operation out

`SessionHub` (singleton) keeps `Session -> event types`. `OperationOut<TEvent>` is the last handler of the session pipeline: it calls `hub.Out(event, from: session)`. The hub runs the session pipeline without `OperationOut` in each other subscribed session:

```csharp
session.EnqueueAsync(() => SessionPipeline.Builder().Build(session.Services).SendAsync<Unit>(evt));
```

### K4. Dispatcher of a session

Blazor has no DI service for the dispatcher of a circuit. The spike uses the view:

```csharp
protected override void OnInitialized() {
    Session.UseDispatcher(work => InvokeAsync(work));
    Session.Delivered += Render;
}
```

### K5. Unit scope

Microsoft DI has no child scope. `CreateScope()` on a scope makes a sibling of the root, and it shares no scoped service. The spike does this:

```csharp
using var unit = Services.GetRequiredService<IServiceScopeFactory>().CreateScope();
unit.ServiceProvider.GetRequiredService<SessionSlot>().Join(this);   // Session of the unit = parent
```

In the unit, the presenter is a new instance, not the presenter of the session. So `OperationOut` also sends each event of a unit to its parent session (`slot.IsUnit`). The end of the unit does not close the session (`SessionSlot.Dispose` closes only its own session). Test: `A_unit_scope_forwards_its_events_to_its_session`.

## Friction and risks

| Topic | Finding | Risk |
|---|---|---|
| Handler discovery | `HandlersOf` sees only `[AutoRegister]` types. A plain handler with no marker is silently not called | Medium: a silent miss. Add a start warning for a pipeline with no handler |
| Prerender | A Blazor page runs two times: in the HTTP request scope (prerender), then in the circuit scope. A subscription in `OnInitializedAsync` subscribes the prerender session, which ends at the end of the request | Low: subscribe in `OnAfterRenderAsync(firstRender)`. Same class of problem as "call `Watch` before the first `await`" today |
| Render timing | A render after each handler shows half a delivery | Fixed with `Session.Delivered` |
| Order of response and event | Origin: event, then response (always). Other sessions: response first, event later | Lower than today: today the order depends on the busy or idle state of the scope |
| Order of events | Kept for each session by its queue. No order across sessions | Low |
| Threads | Path A runs on the thread of the circuit. Path B runs inside `InvokeAsync` of the target circuit. Circuit X never runs the presenters of circuit Y | Lower than today (today: "the flow of circuit X can run the presenters of circuit Y on the thread of X") |
| Reentrancy | The Blazor context interleaves at each `await`. A delivery to tab 2 can run while tab 2 waits for its own request | Same as today. Handlers must accept a repeat (the spike uses an upsert by ID) |
| Publish cost | The publish adds work to queues and returns. It does not run other sessions | Lower than today (today the publish runs the presenters of each idle live scope) |
| Back pressure | The queue of a session has no limit. A slow or dead circuit keeps events | Medium: add a limit and a drop policy, or close the session |
| Reconnect | During a circuit reconnect, deliveries wait in `InvokeAsync` of a disconnected circuit | Low |
| More than one user | The hub gives each event to each subscriber. A filter by user is the job of the app | Same as `LiveScopes` today. A subscription with a filter is an option |
| Other process | Not tested. The hub is in process | Open: see Q7 |
| Cost | The spike builds a `Pipeline` for each delivery | Low: cache one for each session |
| Errors | An error in one session goes to the log. The origin does not see it | Same as `LiveScopesRunner` today |

## What goes away

| Part today | With session scope |
|---|---|
| `LiveScopes` (32 lines) | Removed. `SessionHub` keeps only the sessions that subscribe |
| `LiveScopesRunner` (39 lines) | Removed. No runner: the origin delivers inline in its own scope |
| `PresenterScope` (52 lines) and its "flow that runs the queue" | Removed. A plain queue for each session (`Session.EnqueueAsync`, 7 lines) replaces it. The queue does not go away, but it is simpler: the dispatcher of the session runs it, not the flow of a publish |
| The presenter pipeline, `CallsPresenters`, `AfterHandled<Presenter>` | Replaced by the session pipeline. `Changed` comes from the presenter or from `Session.Delivered` |
| `PresenterWatcher.MakeTheScopeLive` and `InvokeAsync` in `OnChanged` | Removed. All presenter changes run on the dispatcher of the session |
| Doc rules on threads and on "busy or idle" order (`docs/presenter-events.md`) | About 8 rules become 3 |
| `PresenterValidator<>` | Open: keep validators in the session pipeline or drop them |

New parts: `Session`, `SessionSlot`, `SessionHub`, `OperationOut<>`, a dispatcher binding, a `CircuitHandler`. The spike plugin has about 310 lines with the unit scope and the test helpers, and the removed parts have about 125 lines plus the pipeline glue. So the code is not smaller. The rules are simpler, and each thread question has one answer.

## Baseline against Umpire

`Baseline/` is a plain Blazor server app: `Microsoft.NET.Sdk.Web`, no Umpire package, no source mode. Its own `Directory.Build.props`, `Directory.Build.targets` and `Directory.Packages.props` stop the import of the repository files. It has 185 lines of C# and Razor:

| File | Job |
|---|---|
| `Baseline/App/BaselineApp.cs` | The app class: composes the services and runs the web host |
| `Baseline/App/Bus.cs` | The bus: `Send` gives a response, `Publish` calls each `IEventHandler<T>` of the same scope |
| `Baseline/App/Ping.cs` | `Ping`, `PingResponse`, `Ponged`, and `PingHandler` (it publishes `Ponged`) |
| `Baseline/App/PingPresenter.cs` | The presenter (scoped, `IEventHandler<Ponged>`), `Foo<T>` and its scoped tally |
| `Baseline/App/OperationOut.cs` | The host subscriptions: the scope and the `InvokeAsync` of each circuit, and `OutHandler<T>` |
| `Baseline/Components/Pages/PingPage.razor` | The page: Ping, the list of pongs, the subscription in `OnAfterRender(firstRender)` |

Run it:

```bash
cd spikes/session-scope/Baseline && dotnet build
ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://127.0.0.1:5098 dotnet artifacts~/bin/Baseline/debug/Baseline.dll &
node e2e/two-tabs.js        # the same 10 checks as the Umpire version, port 5098
```

Result: 10 of 10 checks pass on the first run. The Umpire version needed three fixes after its first run (the handler discovery, the render, the order).

### Path A

| Need | Baseline | Umpire version | Umpire part that causes the difference |
|---|---|---|---|
| The request runs in the circuit scope | Yes: `Bus` is scoped, the page gets it from the circuit scope | Yes: `IRequestSender` from the circuit scope. No change | None |
| A plain class gets the event in the same scope | Yes: `GetServices<IEventHandler<T>>()` of the scope | Only after K1: a second broadcast pipeline and an `[AutoRegister]` marker | 1. The event pipeline takes only the classes of `IntegrationEventHandler<>`: `packs/Vsa/Kernel/Handlers/Events/EventHandlerServiceCollectionExtensions.cs:11`. 2. The presenter pipeline takes only `Presenter`: `packs/Vsa/Kernel/Presenters/PresenterServiceCollectionExtensions.cs:14`. 3. `HandlersOf` finds only `[AutoRegister]` types, with no warning: `framework/Kernel/Messages/Pipeline/Pipeline.cs:86`, `framework/Kernel/Scan/AppTypes.cs:44` and `:51`, `framework/Kernel/Scan/MarkedTypes.cs:16` |
| An open `Foo<T>` handles the event | Yes: `AddScoped(typeof(IEventHandler<>), typeof(Foo<>))` | Yes, after the marker. The pipeline closes it | Same as above |
| Order: event, then response | Yes | Yes | None |

### Path B

| Need | Baseline | Umpire version | Umpire part that causes the difference |
|---|---|---|---|
| A subscription with the scope and `InvokeAsync` of the circuit | `OperationOut.Subscribe(scope, InvokeAsync, StateHasChanged)` from the page | `Session` + `SessionSlot` (K2), `SessionView` (K4), `SessionCircuitHandler` | Not Umpire: Blazor has no DI service for the dispatcher in both versions. The extra `Session` type is for the hosts with one scope for each operation: `framework/Kernel/Hosts/LocalHost.cs:38` and `:49`, `framework/Kernel/Hosts/Console/ConsoleHost.cs:80`. Blazor alone does not need it |
| Deliver to the other scope without a new operation out | `Bus.Publish(e, withOut: false)` skips `OutHandler<T>` | A second pipeline built for each delivery (K3) | `Pipeline.RunAsync` is internal (`framework/Kernel/Messages/Pipeline/Pipeline.cs:38`), so a plugin cannot run a pipeline on a scope of its choice. It must `Build` a new pipeline (`PipelineBuilder.cs:103`). Also a broadcast runs the next pipelines only if the first is accepted (`framework/Kernel/Messages/Pipeline/Pipelines.cs:56`) |
| One render after the full delivery | Yes: `delivered` callback after `Publish` | Added after a failure (`Session.Delivered`) | The presenter model renders after each handler: `AfterHandled<Presenter>` in `packs/Vsa/Kernel/Presenters/PresenterPipelineBuilderExtensions.cs:9`, then `InvokeAsync(StateHasChanged)` in `packs/Vsa/Kernel/Views/PresenterWatcher.cs:32`. The spike copied that model first |
| Order of a burst | Kept: the hub calls `InvokeAsync` in the order of the publish, and Blazor runs the posts in order | A queue for each session (`Session.EnqueueAsync`) | Not Umpire. The Umpire version also serves sessions with no Blazor dispatcher (`LocalHost` tests), where a fire-and-forget task loses the order. In Blazor only, the baseline form is enough |
| Unit scope (K5) | Not built | `SessionSlot.Join` and a forward | Not Umpire: Microsoft DI has no child scope |
| Module handlers only in the origin | Not modeled | Yes: the event pipeline runs one time in the origin | Umpire gives this for free (the separate event pipeline) |

### Summary

| | Baseline | Umpire version |
|---|---|---|
| Lines (the session parts) | 185 (the full app) | 275 (the plugin only) + the feature |
| Fixes after the first run | 0 | 3 |
| Framework parts that work against the idea | — | The handler selection by base class and `[AutoRegister]` (K1), the internal `Pipeline.RunAsync` (K3), the render after each handler (presenter pipeline) |
| Framework parts that are neutral | — | The senders: they already use the scope of the caller. The hub (`IMessageHub`) also |
| Parts that only matter outside Blazor | — | The scope for each host operation (`LocalHost`, `ConsoleHost`): the reason for `Session` and the queue |

Conclusion: the idea is simple in plain .NET. The cost in Umpire comes from three places: the pipeline selects handlers by a base class with `[AutoRegister]`, a plugin cannot run a pipeline in a scope, and the presenter model renders after each handler. `LiveScopes` and `LiveScopesRunner` do not block the idea. The spike did not use them, and they can be removed. The senders need no change.

## Recommendation

**Adopt with changes.** Path A is the current Blazor behavior with a correct handler selection. Path B removes the cross-circuit thread problem and the "busy or idle" order. Before adoption, do these:

1. Put `Session`, `SessionHub` and the session pipeline in the VSA kernel (`Umpire.Vsa.Presenters`), and remove `LiveScopes`, `LiveScopesRunner` and `PresenterScope`.
2. Add `LocalHost.OpenSession()` for Unity and for tests.
3. Add a limit to the queue of each session.
4. Add a start warning when a pipeline has no handler.
5. Give the kernel one call that runs the session pipeline in a given scope, so the hub does not build a pipeline for each delivery (`Pipeline.RunAsync` is internal today).

## Open questions

| # | Question | Options | Opinion |
|---|---|---|---|
| Q1 | Who subscribes? | a) explicit `Session.Subscribe<T>()` (spike); b) implicit: each event type of each session handler that the scope has made; c) a subscription for each view | b for presenters, a for other handlers. A presenter that exists in a scope wants its events |
| Q2 | Does the origin session also get its operation out? | a) no (spike); b) yes, as a second delivery | a. The origin got the event inline |
| Q3 | Does the publish wait for other sessions? | a) no, with `IdleAsync()` for tests (spike); b) yes | a. A wait couples two sessions and can deadlock with two-way traffic |
| Q4 | Unit scope | a) `SessionSlot.Join` and forward to the parent (spike); b) no unit: one scope for each session only; c) a container with child scopes | a, in the kernel. c is a new dependency |
| Q5 | How does the pipeline select session handlers? | a) a marker interface (spike); b) the `Presenter` base; c) all `IIntegrationEventHandler<>` in one event pipeline | b. A presenter keeps one base and the rules (`UMP020101`) stay. c also delivers module handlers to other sessions |
| Q6 | Where does the dispatcher of a circuit come from? | a) the view (spike); b) `SynchronizationContext.Current` in `CircuitHandler.OnCircuitOpenedAsync` | b if a test shows that the callback runs on the circuit context. Not checked in this spike |
| Q7 | Sessions in another process (CLI, Unity, another server) | a) in process only; b) the hub sends an `Operation` (name and string values) to a transport, the reverse of `IOperationConverter` | a now, b later. The `Operation` form fits an operation out |
| Q8 | A slow session | a) no limit (spike); b) a limit, then drop the oldest; c) a limit, then close the session | c. A view that is too slow loads its state again |
