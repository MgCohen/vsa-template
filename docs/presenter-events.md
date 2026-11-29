# Presenter events

A presenter is the interface between the views and one module. A module has one or more presenters, and a presenter never covers two modules. A view that shows more than one module uses the presenter of each module.

Changes go in two directions:

| Direction | Path |
|---|---|
| Top down | A view calls a presenter method. The presenter publishes a request on `IBus` (`Run`), and changes its state from the result. `Run` puts the message of the `Error` of the result on the `OpState` |
| Bottom up | A handler publishes an event. The presenter gets it (`IIntegrationEventHandler<TEvent>`), changes its state, and raises `Changed` |

The bottom-up path works at the presenter level. It does not need a view: a view only listens to `Changed` and renders.

## Flow

A presenter is a plain event handler on the bus (`docs/handler-pipeline.md`). It has no pipeline of its own.

```text
view ──▶ presenter method ──▶ IBus.Publish(request)          in the scope of the view (the circuit)
                               └─ request handler ──▶ IBus.Publish(event)
                                   └─ the IntegrationEvent pipeline, in the same scope:
                                        each IntegrationEventHandler<TEvent> of the modules
                                        each presenter of the event, then Changed of that presenter
PresenterWatcher ──Changed──▶ InvokeAsync(StateHasChanged)
```

## Parts

| Part | Project | Job |
|---|---|---|
| `IIntegrationEventHandler<TEvent>` | `Umpire.Vsa.Handlers.Events` | The one handler shape for an event: `HandleAsync(IEnvelope<TEvent>)`. A presenter implements it one time for each event that it shows. The event pipeline takes each class that implements it |
| `Presenter` | `Umpire.Vsa.Presenters` | The base of each presenter. It has `[AutoRegister]`, so each presenter is scoped. Its constructor takes `IBus` |
| `AddPresenters` | `Umpire.Vsa.Presenters` | Raises `Changed` after each handled event of a presenter (`AddAfterHandled<Presenter>`). A presenter with a lifetime other than `Scoped` stops the start |
| `PresenterWatcher` | `Umpire.Vsa.Views` | The base of a component that shows one or more presenters. `Watch(a, b)` listens to `Changed` of each presenter and renders |
| `PresenterComponent<T>` | `Umpire.Vsa.Views` | A `PresenterWatcher` for one presenter, given as the `Presenter` parameter |

## Scopes

A presenter gets the events that are published in its own scope. In a Blazor app the scope is the circuit, so a presenter gets the events of the requests of its own page. A presenter of another circuit gets nothing: the forward of an event to the other scopes is layer 2, for later.

| App | Scope of a presenter | Context of the scope |
|---|---|---|
| Blazor | One for each circuit | The circuit: a publish from another thread runs on it |
| Unity | One for each page, or one for the app | The main thread (vsa-unity) |
| Test | The scope that the test makes | None, unless the test sets one |

## Rules

- A presenter constructor takes only services that each scope has. The type scan subscribes each presenter app-wide, so a scope with no client (an `/api` call, a console run) also makes the presenters of the events that it publishes, and drops them at its end. That cost is accepted for now (MgCohen/vsa-template#436).
- A presenter constructor does not publish.
- The handlers of one event have no order. The module handlers of the event and the presenters run in one pipeline, nearest message type first.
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

A component that combines two modules:

```csharp
public sealed partial class TrayView : PresenterWatcher {
    [Parameter, EditorRequired] public HandPresenter Hand { get; set; } = default!;
    [Parameter, EditorRequired] public PoolPresenter Pool { get; set; } = default!;

    protected override void OnParametersSet() => Watch(Hand, Pool);
}
```
