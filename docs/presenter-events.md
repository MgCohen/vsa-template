# Presenter events

A presenter is the interface between the views and one module. A module has one or more presenters, and a presenter never covers two modules. A view that shows more than one module uses the presenter of each module.

Changes go in two directions:

| Direction | Path |
|---|---|
| Top down | A view calls a presenter method. The presenter sends a request with `IRequestSender` (`Run`), and changes its state from the result. `Run` puts the message of the `Error` of the result on the `OpState` |
| Bottom up | A handler publishes an event. The presenter gets it (`IIntegrationEventHandler<TEvent>`), changes its state, and raises `Changed` |

The bottom-up path works at the presenter level. It does not need a view: a view only listens to `Changed` and renders.

## Sessions

A session is one client of the app: one Blazor circuit, one Unity screen, one test. A session is one DI scope. Its presenters and its senders come from that scope, so a request of the session runs in the scope of the session, and the events of its handlers are published in that scope.

| Layer | Who gets the event | How |
|---|---|---|
| 1. The same session | The presenters of the session that publishes | In the scope of the publish, through the queue of the session. The publish waits for them if the session is idle |
| 2. Another session in the same process | The presenters of each other open session | In the scope of that session, through its queue and its dispatcher. The publish does not wait |
| 3. Another process | Not supported yet | — |

```text
module handler (scope of session A) ──PublishAsync──▶ Pipelines.PublishAsync
   1. the event pipeline: each IntegrationEventHandler<TEvent>, in the scope of the publish
   2. if 1 is Accepted: the presenter pipeline, HandlersOf(Presenter), HandlersFrom<SessionPresenters>
        SessionRunner: for each open session
          add the delivery to the queue of the session (session A: the envelope of the publish;
            another session: an envelope in the scope of that session)
          the queue runs one delivery at a time, through the dispatcher of the session
          the publish waits only for the delivery to session A, and only if session A was idle
        one delivery: each presenter of the event that exists in the session, then Changed of that presenter
PresenterWatcher ──Changed──▶ InvokeAsync(StateHasChanged)
```

## Parts

| Part | Project | Job |
|---|---|---|
| `IIntegrationEventHandler<TEvent>` | `Umpire.Vsa.Handlers.Events` | The one handler shape for an event: `HandleAsync(IEnvelope<TEvent>)`. A presenter implements it one time for each event that it shows. It has no `[AutoRegister]` |
| `CallsPresenters()` | `Umpire.Vsa.Presenters` | The call of the presenter pipeline: `EventHandlerCall<>`, then `Changed` after each `HandleAsync` that completes, also with an error result |
| `Presenter` | `Umpire.Vsa.Presenters` | The base of each presenter. It has `[AutoRegister]`, so the core step registers each presenter as scoped |
| `Session` | `Umpire.Vsa.Presenters` | Scoped service: the session of a scope. `Open(dispatcher)` makes the session get events, `Close()` and the end of the scope stop them. It keeps the presenters of the scope and the queue of the deliveries |
| `Sessions` | `Umpire.Vsa.Presenters` | Singleton: the open sessions of the app. `IdleAsync()` waits until each queued delivery is done (for tests) |
| `SessionRunner` | `Umpire.Vsa.Presenters` | The runner of the presenter pipeline. It adds one delivery to the queue of each open session, and logs each error |
| `SessionPresenters` | `Umpire.Vsa.Presenters` | The handler source of the presenter pipeline (`HandlersFrom<SessionPresenters>()`): it gives only the presenters that exist in the session |
| `TrackPresenters` | `Umpire.Vsa.Presenters` | Changes the registration of each presenter, so that the `Session` of its scope keeps it. `VsaKernel` calls it after the modules (`ConfigureAfterModules`) |
| `AddPresenters` | `Umpire.Vsa.Presenters` | Adds `Sessions`, `Session` and the presenter pipeline. A presenter with a lifetime other than `Scoped` stops the start |
| `PresenterWatcher` | `Umpire.Vsa.Views` | The base of a component that shows one or more presenters. `Watch(a, b)` opens the `Session` of the circuit with `InvokeAsync` as its dispatcher, listens to `Changed` of each presenter and renders |
| `PresenterComponent<T>` | `Umpire.Vsa.Views` | A `PresenterWatcher` for one presenter, given as the `Presenter` parameter |
| `LocalHost.OpenSession()` | `Umpire.Kernels` | A `LocalSession`: one scope that the caller keeps. `session.SendAsync(request)` sends each request in that scope |

## Open a session

A scope gets presenter events only when its `Session` is open.

| App | Session | Opens the session |
|---|---|---|
| Blazor | One for each circuit | The first `PresenterWatcher` of the circuit, with `InvokeAsync` as the dispatcher |
| Unity | One for each screen, or one for the app | The shell or the screen: `host.OpenSession()`, then `session.Services.GetRequiredService<Session>().Open(dispatcher)` with a main-thread dispatcher |
| Test | The test scope | The test: `GetRequiredService<Session>().Open()`. With no dispatcher, a delivery runs on a pool thread |

- Dispose each scope that opens a session. The end of the scope closes the session. A scope that you do not dispose stays open: it keeps its presenters and gets each event until the app stops. Blazor disposes the scope of a circuit at the end of the circuit.
- Resolve `Session` in a scope only. A resolve from the root provider throws `InvalidOperationException`.
- A session gets the events that are published after it opens. A `PresenterWatcher` opens it in `Watch`. Call `Watch` in `OnParametersSet`, before the first `await`. `PresenterComponent<T>` calls `Watch` in `OnParametersSet`.
- A Blazor page runs two times: one time in the scope of the HTTP request (prerender), then in the scope of the circuit. The session of the prerender ends at the end of the request.

## Rules

- A delivery calls only the presenters that exist in the session. It does not make a presenter. Resolve or inject a presenter before the events that it must get.
- Each presenter of an open session gets its events, also when no view shows it. A session gets no more events after its end.
- `Sessions` is one for the app. Each presenter of the event type gets the event, in each open session (for example each circuit). In an app with more than one user, the presenter must ignore the events that are not for its user.
- Each session has a queue. The presenters of one session get one event at a time, in the order of the queue. The handlers of one event have no order.
- The dispatcher of the session runs each delivery. In Blazor it is `InvokeAsync` of the circuit, so a delivery runs on the thread of the circuit, and a circuit never runs the presenters of another circuit. In Unity it is the main thread.
- The publish waits for the delivery to its own session if that session is idle. It does not wait for another session, and it does not wait when its own session is busy (for example a presenter handler that sends a request that publishes). So a publish never waits for another flow, and two sessions that publish to each other cannot deadlock.
- The order of a response and its event:

  | Sender of the request | Order in the session of the sender | Order in another session |
  |---|---|---|
  | A view or a presenter method, outside a delivery | The event, then the response | The response comes first. The event comes later |
  | A presenter handler, during a delivery | The response, then the event | The response comes first. The event comes later |

  Make `HandleAsync` safe for a change that the presenter has already applied, for example replace by ID.
- The runner checks that the session is open before the delivery. If the session ends during the delivery, the next presenters get nothing, and the runner logs no error for an ended session.
- If a handler throws or returns an error, the next handler runs. The log gets each exception with its stack trace (`Envelope.HandlerExceptions`). If no handler throws, it gets the first error of the delivery.
- `Changed` is raised after each handler that completes, also with an error result. It is not raised after a handler that throws or after a cancellation, so a view does not render a state that a throw left half changed. A `Changed` listener that throws is an error of its handler.
- A delivery keeps the token of its publish. If that token is cancelled, an `OperationCanceledException` stops the delivery to that session, and it is not an error.
- `IIntegrationEventHandler<TEvent>` has no `[AutoRegister]`. The event pipeline takes the classes of `IntegrationEventHandler<TEvent>`, and the presenter pipeline takes the classes of `Presenter` that are event handlers. A class has one base class, so a presenter is never a module handler.
- One presenter can show many events: it implements `IIntegrationEventHandler<T>` one time for each event.
- An open presenter, for example `GaugePresenter<T> where T : struct, IGauge`, is closed for each `[AutoClose]` type that meets its constraints, the same as an open handler (`docs/composition.md`). If its event type does not use each type parameter (here `GaugeRead`), the presenter needs one `[AutoClose]` type that fits, else the start stops with a message (MgCohen/vsa-template#214).
- `Presenter` is a service, with one forward for each presenter. Thus `GetServices<Presenter>()` in a scope makes each presenter of that scope.
- The presenter pipeline runs only the validators of `PresenterValidator<TEvent>`, one time for each session. A `Validator<TEvent>` runs one time, in the event pipeline. A presenter validator that rejects keeps the event from the presenters of that session, and the publish stays accepted.
- Each session gets its own envelope. `Envelope.Services` is the provider of the session, and `Envelope.Cancellation` is the token of the publish.
- The presenter pipeline runs after the event pipeline. Publish an event after the change is saved, so that a view does not show a change that a rollback removes.
- A presenter does not publish events, and does not use `IIntegrationEventPublisher` or `Pipelines` (`UMP020101`). To change state, it sends a request with `IRequestSender`, and the request handler publishes the event.
- A presenter shows the events of its own module only. The definition lets `Presenters` use the `Contracts.Events` of its own module only (`UMP020101`).
- The definition lets `Presenters` use `Handlers.Events` of the kernel, for `IIntegrationEventHandler<TEvent>` (`rules.For<Presenters>().Uses<Handlers.Events>().Under<Kernel>()`).

## Tests

A publish from a scope that is not open, or from the root provider, does not wait for the sessions. Wait for them before an assert:

```csharp
using var scope = services.CreateScope();
scope.ServiceProvider.GetRequiredService<Session>().Open();
var presenter = scope.ServiceProvider.GetRequiredService<BellPresenter>();

await services.GetRequiredService<IIntegrationEventPublisher>().PublishAsync(new Rang("door"), ct);
await services.GetRequiredService<Sessions>().IdleAsync();
```

A publish from the scope of the session waits for its own presenters, so no `IdleAsync` is necessary.

## Example

```csharp
public sealed class BellPresenter(IRequestSender requests) : Presenter(requests), IIntegrationEventHandler<Rang> {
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
