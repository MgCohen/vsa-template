# Handover: the scope work

The scope work gives a long scope to each client, a router that sends presenter events to the other long scopes, and a pipeline setting `AcrossScopes()`. It builds on the unified bus (#438) and the app builder (#442). Each design point has an answer in `docs/handover/open-questions.md` (entries of 2026-11-29, "Session questions Q2 and Q3" to "Session or scope, D5").

## The target flow

```text
Unity main thread (scope U, joined)        Blazor tab B (scope B, joined)
  click ──▶ Publish(CreateNoteRequest)
            └─ handler ──▶ Publish(NoteCreated)
                 ├─ event pipeline      scope U only, one time
                 └─ presenter pipeline  AcrossScopes
                      ├─ scope U ──▶ presenters, main thread
                      └─ router ──▶ scope B, no wait
                                     └─ Bus.OnContext ──▶ circuit thread of B
                                          └─ presenters of B ──▶ render
/api request (short scope, not joined) ──▶ gets nothing from the router
```

## Start

1. Make a branch from `claude/app-builder` (#442, which is stacked on #438).
2. Open the PR against `claude/app-builder`. When #438 and #442 are on `main`, change the base of the PR to `main`.
3. A review session pushes fixes to `claude/unified-bus` and `claude/app-builder`. When `claude/app-builder` gets new commits, merge it into your branch. Do not rebase. Expect small conflicts in `Pipelines.cs` and `PipelineServiceCollectionExtensions.cs`.
4. Read `AGENTS.md` and `docs/presenter-events.md` of your branch. Read the decisions and this file from `main`, because `claude/app-builder` does not have them: `git show origin/main:docs/handover/open-questions.md`.
5. Run the inner loop one time to get a baseline (see the Tests section of `AGENTS.md`).

## The decisions that this work builds

| Code | Decision | Record |
|---|---|---|
| D1 | `LocalHost` keeps one scope from `Run` to `Stop` | #441 |
| D2 | `/api` keeps a new scope for each request | #441 |
| D3 | `CompileHost` leaves `LocalHost`: a scope for each call | #441 |
| D5 | No session type. A host joins a long scope to the router | #449 |
| Q2 | The router skips the scope where the event started | #441 |
| Q3 | A publish does not wait for other scopes | #441 |
| Q5 | `AcrossScopes()`: the presenter pipeline runs across scopes | #445 |
| Q6 | The bus puts each publish on the thread of its scope | #447 |
| Q7 | The router reaches only its own process | #448 |
| Q8 | No queue limit. The router forgets an ended scope | #448 |

## Steps

### 1. One scope for `LocalHost` (D1, Q6)

- `src/framework/Kernel/Hosts/LocalHost.cs`: `SendMessageAsync` and `SendOperationAsync` each make a scope (`provider.CreateScope()`). Make one scope in `Start`, use it for each send, and dispose it in `Dispose`.
- Set the `ScopeContext` of that scope to `SynchronizationContext.Current` at `Start`. In Unity, `Run` is on the main thread. With no context, a publish runs on the caller thread.
- Join the scope to the router (step 4).
- Examine the tests that expect a new scope for each send, for example in `tests/Composition.Tests` and `src/packs/Vsa/Tests/Unit/`. A unit test base can keep one scope for each test.

### 2. `CompileHost` leaves `LocalHost` (D3)

- `src/engine/Entries/Analyzer/CompileHost.cs` is `CompileHost : LocalHost`. The compiler calls it from many threads at the same time, so it keeps a scope for each call.
- Make it a host of its own, on `AppHost`, with the send code that it needs. It does not join the router.

### 3. Two pipelines on one message type (Q5)

- `EventHandlerServiceCollectionExtensions.AddEventHandlers` adds one pipeline on `IntegrationEvent` with `HandlersOf(typeof(IIntegrationEventHandler<>))`. It takes presenters too.
- Make two pipelines on `IntegrationEvent`, split by the handler filter:
  - The event pipeline: each `IIntegrationEventHandler<>` except `Presenter`, with the event hooks.
  - The presenter pipeline: `HandlersOf(typeof(Presenter))`, with `AcrossScopes()`.
- Check first that the kernel supports two pipelines on the same message type. The tests of #438 use different message types (`Composition.Tests/Bus/BusTests.cs`). If not, add it, with a test.
- Add an exclusion to the handler filter, for example `Except(typeof(Presenter))`.
- `AddAfterHandled<Presenter>` raises `Changed`. Keep it on the presenter pipeline.

### 4. The router (Q2, Q3, Q7, Q8, D5)

- One small class in the kernel bus (`src/framework/Kernel/Messages/Bus/`). No public type for the hosts other than "join a scope" and its `IDisposable`.
- A host joins a long scope: `WebHost` in `CircuitContext` when the circuit opens, `LocalHost` in `Start`. The join ends when the scope is disposed.
- `/api`, `ConsoleHost` and `CompileHost` do not join.
- When a pipeline with `AcrossScopes()` ends its run in the origin scope, the router runs the same pipeline in each other joined scope:
  - It skips the origin scope (Q2).
  - It does not wait (Q3). An error or a throw in another scope does not change the result of the origin.
  - It runs only that pipeline, through the bus of the target scope, so `Bus.OnContext` puts the run on the thread of that scope (Q6).
  - It has no queue limit (Q8).
- A call that runs one pipeline in a given scope is necessary. Make it internal to the kernel.

### 5. The setting `AcrossScopes()` (Q5)

- Add it to `PipelineBuilder` next to `SingleHandler()` and `EndsRun()`.
- The default is off. Only the VSA presenter pipeline sets it.
- No event needs a mark: an event goes out if a pipeline with the setting has a handler for it.

### 6. Docs and tests

- Docs: `docs/presenter-events.md` ("Scopes" and the flow), `docs/handler-pipeline.md` (the setting), `docs/composition.md` (host scopes), `docs/vocabulary.md` (the term below), `AGENTS.md`.
- Tests:
  - The router: the origin is skipped, other joined scopes get the run, a scope that is not joined gets nothing, an ended scope gets nothing, and a throw in another scope does not change the origin result.
  - The two pipelines: a state handler runs one time when two scopes are joined.
  - `LocalHost`: two sends share one scope.
  - Playwright on Notes, two tabs: a note added in tab A shows in tab B with no reload.
- Run the full set one time before the PR.

The term for `docs/vocabulary.md`:

> **Scope:** one DI scope that a host opens for one client, with its own bus and thread. A long scope joins the router and gets the events of other scopes. A short scope does not.

## Done

- The PR is open with the full set green: against `claude/app-builder`, or `main` after #438 and #442 merge.
- The two-tab Playwright test passes.
- Tracker items V61 and V62 show the PR.

## Rules

- `AGENTS.md` holds the code rules: no comments in C#, no tuples, no `global::`, `netstandard2.0` in the portable projects.
- Never skip or disable a test.
- With other agents on the same machine: set `MSBUILDDISABLENODEREUSE=1` and your own `SharedCompilationId`. Do not run `dotnet build-server shutdown`.

## Non-goals

- No `Session` type. Reason: a long scope that joins the router covers each need (D5).
- No router to other processes. Reason: it waits for the notification design (Q7).
- No thread control API. Reason: no case needs it yet (#446).
- No queue limit for a slow scope. Reason: a slow scope affects only itself (Q8).

## Open questions

- Presenters in a short scope: the presenter pipeline still makes presenters in an `/api` scope that publishes an event (#436). Is that acceptable until the event, presenter and view design (tracker V61)?
- Scoped state in a long scope: no rule yet (Q4). Examine #409 if a store with state appears.
