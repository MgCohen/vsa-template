# Presenter events

A presenter is the interface between the views and one module. A module has one or more presenters, and a presenter never covers two modules. A view that shows more than one module uses the presenter of each module.

Changes go in two directions:

| Direction | Path |
|---|---|
| Top down | A view calls a presenter method. The presenter publishes a request on `IBus` (`Run(request, apply)`), and `apply` changes its state from the response. Each action has an `Op` (`OpOf(action)`): `Busy` while the request runs, and `Error` with the message of the `Error` of the result. A second call of a busy action does nothing |
| Bottom up | A handler publishes an event. The presenter gets it (`IIntegrationEventHandler<TEvent>`), changes its state, and raises `Changed` |

The bottom-up path works at the presenter level. It does not need a view: a view only listens to `Changed` and renders.

## Flow

A presenter is an event handler on the bus (`docs/handler-pipeline.md`). `IntegrationEvent` has two pipelines: the event pipeline and the presenter pipeline. The presenter pipeline runs across scopes (`AcrossScopes()`).

```text
Tab A (scope A, joined)                          Tab B (scope B, joined)
view ──▶ presenter method ──▶ IBus.Publish(request)
          └─ request handler ──▶ IBus.Publish(event)
               ├─ event pipeline        scope A only, one time:
               │    the event hooks, each IntegrationEventHandler<TEvent>
               └─ presenter pipeline    AcrossScopes, if the event pipeline continued:
                    ├─ scope A ──▶ each presenter of the event, then Changed
                    └─ router ──▶ scope B, no wait
                                   └─ the context of scope B (the circuit of tab B)
                                        └─ each presenter of the event, then Changed
PresenterWatcher ──Changed──▶ InvokeAsync(StateHasChanged)
/api request (short scope, not joined) ──▶ gets nothing from the router
```

## Parts

| Part | Project | Job |
|---|---|---|
| `IIntegrationEventHandler<TEvent>` | `Umpire.Vsa.Handlers.Events` | The one handler shape for an event: `HandleAsync(IEnvelope<TEvent>)`. A presenter implements it one time for each event that it shows. The event pipeline takes each class that implements it |
| `Presenter` | `Umpire.Vsa.Presenters` | The base of each presenter. It has `[AutoRegister]`, so each presenter is scoped. Its constructor takes `IBus`. `Run` publishes a request and applies the response before the last `Changed`. `OnShownAsync` runs when the first view shows the presenter (`ShowAsync`), for example to load the data |
| `Op`, `ItemAction`, `Choice`, `Aria`, `INavigator` | `Umpire.Vsa.Presenters` | The state of one action, the action of one row, one option of a select, the text of an `aria-` value, and the navigation of a presenter |
| `AddPresenters` | `Umpire.Vsa.Presenters` | Adds the presenter pipeline: `HandlersOf(typeof(Presenter))` with `AcrossScopes()`. Raises `Changed` after each handled event of a presenter in each pipeline (`AddAfterHandled<Presenter>`). A presenter with a lifetime other than `Scoped` stops the start |
| `AddEventHandlers(typeof(Presenter))` | `Umpire.Vsa.Handlers.Events` | Adds the event pipeline with the event hooks. `VsaKernel` gives `Presenter` as the excluded base (`Except`) |
| `View` | `Umpire.Hosts.Web` | The base of each view. It seals the lifecycle methods of `ComponentBase`, so a view only renders. `ViewsRoot` and `PageLayout` inherit it |
| `PresenterWatcher` | `Umpire.Vsa.Views` | The base of the presenter views. It listens to `Changed` of its presenters and renders. After the first render it calls `ShowAsync` of each presenter, and `Hide` when the view goes |
| `PresenterPage<T>` | `Umpire.Vsa.Views` | A routable page (`@page`) for one presenter. It injects `T` |
| `PresenterComponent<T>` | `Umpire.Vsa.Views` | A panel in a page for one presenter. It injects `T`, so the page gives it no parameter |
| `ViewsPlugin` | `Umpire.Vsa.Views` | A plugin module that registers `INavigator` for the web. The module scan finds it |

## Scopes

A scope is one DI scope that a host opens for one client, with its own bus and context (`docs/vocabulary.md`). A long scope joins the router, so its presenters also get the events of the other scopes. A short scope does not join: its presenters get only the events of its own publishes.

| Host | Scope | Joins the router | Context of the scope |
|---|---|---|---|
| `WebHost`, Blazor | One for each circuit, from open to close | Yes, when the circuit opens (`CircuitContext`) | The circuit |
| `WebHost`, `/api` | One for each request | No | None |
| `LocalHost` | One from `Run` to the stop | Yes, at `Start` | The `SynchronizationContext` of `Start`: the main thread in Unity |
| `ConsoleHost` | One for the operation | No | None |
| `CompileHost` | One for each send | No | None |
| Test | The scope that the test makes | If the test calls `JoinRouter()` | None, unless the test sets one |

The router obeys these rules:

- It runs only the pipelines with `AcrossScopes()`. In VSA that is the presenter pipeline, so each module event handler runs one time, in the scope of the publish.
- It skips the scope of the publish, because that scope ran the pipeline itself.
- It runs the pipeline in each other joined scope on the context of that scope, through the bus of that scope.
- The publish does not wait for the other scopes. An error or a throw in another scope does not change the result of the publish. The router writes it to the log as a warning.
- A scope leaves the router when it is disposed, or when the `IDisposable` of `JoinRouter()` is disposed.
- The router reaches the scopes of its own process only. It has no queue limit: a slow scope makes only its own presenters late.

## Rules

- A presenter constructor takes only services that each scope has. The type scan subscribes each presenter app-wide, so a scope with no client (an `/api` call, a console run) also makes the presenters of the events that it publishes, and drops them at its end. That cost is accepted for now (MgCohen/vsa-template#436).
- A presenter constructor does not publish.
- The module handlers of an event run first, in the event pipeline. The presenters run after them, in the presenter pipeline. The handlers in one pipeline have no order.
- A rejection or an `EndRun` in the event pipeline (a validator, a before step or a `BeforeEventHook`) stops the presenter pipeline, so no presenter of any scope gets that event. An error or a throw of a module event handler does not stop it.
- `Changed` is raised after each handler that completes, also with an error result. It is not raised after a handler that throws, so a view does not render a state that a throw left half changed.
- If a presenter handler throws or returns an error, the next handler runs, and the error is the result of the publish.
- The event comes before the response: the handler publishes the event inside the run of the request (`InlineRunner`), so the presenter has the change when `Run` ends. Make `HandleAsync` safe for a change that the presenter already applied, for example replace by ID.
- Do not block on `Publish` (`.Result`, `.Wait()`) on the thread of the circuit or the main thread.
- Publish an event after the change is saved, so that a view does not show a change that a rollback removes.
- A presenter shows the events of its own module only. The definition lets `Presenters` use the `Contracts.Events` of its own module only (`UMP020101`).
- The definition lets `Presenters` use `Handlers.Events` of the kernel, for `IIntegrationEventHandler<TEvent>`.
- A presenter does not publish events: it publishes requests, and the request handler publishes the event. With one bus, the type rule on the publisher is gone. The rule comes back as a rule on the creation of event types, later.
- One presenter can show many events: it implements `IIntegrationEventHandler<T>` one time for each event.
- An open presenter, for example `GaugePresenter<T> where T : struct, IGauge`, is closed for each `[AutoClose]` type that meets its constraints, the same as an open handler (`docs/composition.md`). If its event type does not use each type parameter (here `GaugeRead`), the presenter needs one `[AutoClose]` type that fits, else the start stops with a message (MgCohen/vsa-template#214).
- A view renders on its own thread: `PresenterWatcher` calls `InvokeAsync(StateHasChanged)`.

## Example

```csharp
public sealed class BellPresenter(IBus bus) : Presenter(bus), IIntegrationEventHandler<Rang> {
    public string? Last { get; private set; }

    public Task<Result<Unit>> HandleAsync(IEnvelope<Rang> envelope) {
        Last = envelope.Message.Bell;
        return Task.FromResult<Result<Unit>>(Unit.Value);
    }
}
```

A component for one presenter:

```razor
@inherits PresenterComponent<BellPresenter>
<p>@Presenter.Last</p>
```

A presenter is scoped, so each view of one circuit gets the same instance. A panel has no parameters, so it does not render again when its page renders. A view of two presenters has no base yet (#430).
