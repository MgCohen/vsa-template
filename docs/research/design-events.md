# Design: one event model

Status: design discussion, not adopted. Date: 2026-11-29.

Scope: how an event reaches its handlers in the same client (layer 1, one DI scope, for example one Blazor circuit) and in other clients of the same process (layer 2, another tab or another Unity screen). Layer 3 (other processes) is out of scope.

## Summary

- Today a publish runs two pipelines: the event pipeline (module handlers) and the presenter pipeline (presenters in each live scope). Most of the differences between them are accidents of that split. One difference is a real requirement: a module handler runs one time for each event, not one time for each client.
- Proposal: one event pipeline. A publish calls each handler of the event in the scope of the publish: a module handler, a presenter, or any other class. Another scope gets the event only if an object in that scope subscribes. The subscription delivery calls only the subscribed objects, so a module handler never runs twice.
- `Changed` is not a framework concern. The pipeline raises nothing. A subscription delivery ends with one signal for its scope, and the view renders on it.
- The VSA rules about presenters are use rules on folders. They do not depend on the routing, and they stay as they are.
- The engine uses no event. It is not affected.

## 1. Why two pipelines today

The presenter pipeline exists because of one need: a publish in circuit X must update the presenters of circuit Y. The event pipeline runs in the scope of the publish only. So the presenter pipeline got its own runner (`LiveScopesRunner`) that runs it again in each live scope. After that, each other difference followed from "it is a second pipeline", not from a need.

| Behavior | Event pipeline | Presenter pipeline | Real requirement? |
|---|---|---|---|
| Who is called | Classes of `IntegrationEventHandler<>` | Classes of `Presenter` that implement `IIntegrationEventHandler<>` | No. The handler interface is the same. The selection by base class is the reason that a plain `IIntegrationEventHandler<T>` gets nothing (spike K1) |
| Scope | The scope of the publish | Each live scope (`LiveScopes`), the scope of the publish too | Partly. Other scopes must get the event (layer 2). But "each live scope gets each event" is a broadcast with no subscription. It is the source of the thread and order rules (see `docs/presenter-events.md`, about 8 rules) |
| How often | One time | One time for each live scope | Yes for module handlers: one time only, else a side effect (a write, a command) runs N times. This is the one real difference |
| Hooks | `BeforeEventHook<>`, `AfterEventHook<>` | None | No. A hook is a slice concern on the event. A presenter in the same scope can run after the hooks with no harm |
| Validators | `Validator<TEvent>` | `PresenterValidator<TEvent>`, one time for each scope | No. The only use of a presenter validator is a filter for each scope (for example the user). A presenter can do that filter itself, or a subscription can have a filter |
| `Changed` | None | `AfterHandled<Presenter>(RaiseChanged)` after each handler | No. A render after each handler shows half a delivery (spike, "Render timing"). Blazor already renders after a view action. Only a delivery from another scope needs a render signal, and one signal for each delivery is enough |
| Error handling | The first error is the publish result. A throw of one handler does not stop the next | Logged by the runner. Never in the publish result | Partly. Another client must never fail the publish. A handler in the same scope can be in the result: the publishers in the code do not read the result (`CreateNoteHandler`, `DeleteNoteHandler`) |
| "Only if accepted" | Runs first | Runs only if the event pipeline is `Accepted` (`Pipelines.RunBroadcastAsync`) | No, as a pipeline rule. With one pipeline, a reject of a validator or hook stops each handler. Same effect, no rule |
| Ordering | No order between handlers (by full name) | After the event pipeline. Per scope a queue; idle scope runs on the publish thread, busy scope later | No. The "busy or idle" order and "circuit X runs the presenters of Y on the thread of X" are results of `LiveScopesRunner`. The spike removed both |

Conclusion: the split mixes two questions. "Which classes handle an event" is one question, and its answer is the same for each class. "Which scopes get an event" is the other question, and it is about the subscription, not about the kind of class.

## 2. One event model

### Rule

1. A publish runs one pipeline in the scope of the publish: early steps, validators, before steps, before hooks, each handler of the event in that scope, after hooks, after steps. The handlers are each `IIntegrationEventHandler<TEvent>` of the app, whatever its base class or folder.
2. Another scope gets the event only through a subscription. A subscription is an object of that scope and a dispatcher of that scope. The delivery calls only the subscribed objects, on the dispatcher, in the order of the publishes. The origin scope is never a subscriber of its own events: its handlers got the event in step 1.
3. A subscription delivery does not run the pipeline. The event was accepted in the origin. The validators, the hooks and the module handlers ran there, one time.

```text
handler ──PublishAsync──▶ event pipeline (the scope of the publish, inline)
                          validators, hooks
                          each IIntegrationEventHandler<T>: module handlers, presenters, any class
                          after step ForwardEvent (only if Accepted):
                              Subscriptions.Out(event, from: scope)
                                for each subscription of T in another scope:
                                  dispatcher of that scope ◀── queue (no wait)
                                     subscribed object.HandleAsync(envelope of that scope)
                                     then: Delivered of that scope (one render)
```

### Where each part goes

| Part | Place |
|---|---|
| Hooks | Stay on the one pipeline. They run one time, in the origin. A presenter in the origin scope now runs after the hooks, the same as a module handler |
| `Validator<TEvent>` | Stays on the one pipeline. A reject stops each handler and each forward |
| `PresenterValidator<TEvent>` | Removed. A filter for one client goes in the presenter (`if (e.Author != user) return Done;`) or in the subscription (`Subscribe(this, filter)`). See Q3 |
| `Changed` | Not a framework concern. See below |
| Errors | Same scope: the existing rule of a broadcast (each handler runs, the first error is the result, `HandlerExceptions`). Subscription: the dispatcher logs the error of the subscriber. The origin never sees it |

### `Changed`

`Changed` is a concern of the view, not of the bus.

| Case | Who renders |
|---|---|
| Same scope, the event comes from a view action (the normal case) | The view framework. Blazor renders after the `EventCallback` of the view. The event ran inline, before the response, so the render sees it |
| Other scope | The subscription. After each delivery, it raises `Delivered` for that scope one time. The view base renders on it |
| Same scope, no view action (a timer in the circuit) | The presenter. It calls `Notify()` (the `Changed` of `Presenter`) |

`Presenter` keeps `Changed` and `Run` (busy and error state), because that is the state of the presenter itself. The pipeline no longer calls `RaiseChanged`.

## 3. VSA rules

Each rule about presenters is a folder rule. None needs the routing.

| Rule | Form today | With one model |
|---|---|---|
| A presenter shows only the events of its own module | `For<Presenters>().Uses<Contracts.Events>(Access.Internal)` | Same. A use rule: a type in `Presenters/` cannot name an event type of another module, so it cannot implement its handler |
| A presenter does not publish | `For<Presenters>().Denies<Contracts.Events.Publishing>()` | Same |
| A presenter can implement the handler interface | `For<Presenters>().Uses<Handlers.Events>().Under<Kernel>()` | Same |
| A module handler is in a slice | The `Handlers.Events` layer is `Slices/<Slice>/` | Same |
| A presenter is scoped | Start check in `AddPresenters` | Same check, or a model rule. Each `[AutoRegister]` type is scoped by default |

New in one model: a handler class with no base class in any folder now runs. Before, it was a silent miss (spike, "Handler discovery"). The use rules still limit where it can be: a type in `Domain/` cannot use `Handlers.Events`. One new rule is worth adding: an `IIntegrationEventHandler<>` outside `Slices/` and `Presenters/` gives `UMP020101`. This makes "module handler" and "presenter" a question of the folder only, which is what the rest of VSA does.

## 4. Engine

The engine publishes no event. It has one custom pipeline, `PipelineBuilder<IJobOperation>` in `OperationsPlugin`, for commands, with `OperationRunner` and the after step `RecordOperation`. It does not use `IIntegrationEventPublisher`, `Presenter`, `AfterHandled` or the broadcast path of `Pipelines`. The one model changes only the VSA event registration and the broadcast code in `Pipelines`. No engine code changes. The engine tests of the pipeline (`tests/Composition.Tests/Pipeline/`) need a review for the removed broadcast rule.

## 5. Minimal design

### Kernel: one event pipeline

`IIntegrationEventHandler<T>` gets `[AutoRegister]`, so `HandlersOf` finds each class that implements it (`MarkedTypes.ServicesOf` already reads markers on interfaces, and the default lifetime is scoped).

```csharp
[AutoRegister]
public interface IIntegrationEventHandler<TEvent> : IHandler<TEvent> where TEvent : IntegrationEvent {
    Task<Result<Unit>> HandleAsync(IEnvelope<TEvent> envelope);
}

public static IServiceCollection AddEventHandlers(this IServiceCollection services) {
    services.AddScoped<IIntegrationEventPublisher, InProcessEventPublisher>();
    services.AddSingleton<Subscriptions>();
    services.AddPipeline(new PipelineBuilder<IntegrationEvent>()
        .HandlersOf(typeof(IIntegrationEventHandler<>))
        .CallsEventHandlers()
        .HooksOf(typeof(BeforeEventHook<>), typeof(AfterEventHook<>))
        .AfterStep<ForwardEvent>());
    return services;
}
```

### Subscriptions (layer 2)

In `Umpire.Vsa.Handlers.Events`, about 60 lines. The dispatcher of a scope is a delegate, so Blazor gives `InvokeAsync` and Unity gives its main thread.

```csharp
public sealed class Subscriptions(ILogger<Subscriptions> logger) {
    public IDisposable Subscribe<TEvent>(
        IServiceProvider scope, IIntegrationEventHandler<TEvent> handler, Dispatcher dispatcher)
        where TEvent : IntegrationEvent { ... }

    internal void Out(IntegrationEvent e, IServiceProvider from, CancellationToken ct) {
        foreach (var s in For(e.GetType()).Where(s => s.Scope != from)) {
            s.Dispatcher.Enqueue(() => s.DeliverAsync(e, ct), logger);
        }
    }
}

public delegate Task Dispatcher(Func<Task> work);

sealed class ForwardEvent(Subscriptions subscriptions) : AfterStep<IntegrationEvent> {
    public override Task AfterAsync(IEnvelope<IntegrationEvent> envelope) {
        if (envelope.State == EnvelopeState.Accepted) {
            subscriptions.Out(envelope.Message, envelope.Services, envelope.Cancellation);
        }
        return Task.CompletedTask;
    }
}
```

`Dispatcher.Enqueue` keeps one chain of tasks for each scope, so a burst keeps its order (spike, "Order of a burst"). The queue has a limit (spike Q8).

### View

`PresenterWatcher.Watch(a, b)` subscribes each watched presenter for each event type that it handles, with `InvokeAsync` as the dispatcher, and renders on `Delivered`. `Dispose` ends the subscriptions. The view no longer listens to a `Changed` from the bus.

```csharp
protected void Watch(params Presenter[] presenters) {
    Unwatch();
    subscription = Services.GetRequiredService<Subscriptions>()
        .SubscribeAll(Services, presenters, work => InvokeAsync(work), delivered: StateHasChanged);
    foreach (var p in presenters) { p.Changed += OnChanged; }
}
```

### What it removes

| From main | From #428 |
|---|---|
| The presenter pipeline in `AddPresenters` | The presenter pipeline and `SessionRunner` |
| `LiveScopes`, `LiveScopesRunner`, `PresenterScope` (about 125 lines) | `Sessions`, `SessionPresenters`, the session runner glue |
| `CallsPresenters`, `AfterHandled<Presenter>` (and `AfterHandled` itself, if no other user: today only a test) | The per-session presenter selection |
| `PresenterValidator<>` | Same |
| The broadcast rule "the next pipelines run only if the first is accepted", and the broadcast list in `Pipelines` (`BroadcastsOf`, `RunBroadcastAsync`): one event, one pipeline | The two-pipeline broadcast |
| `PresenterWatcher.MakeTheScopeLive`, the rule "call `Watch` before the first `await`" (a late subscription only misses events from other scopes, and the scope got its own inline) | |
| About 8 rules of `docs/presenter-events.md` on threads, "busy or idle" order and live scopes | |

New parts: `[AutoRegister]` on one interface, `Subscriptions`, `Dispatcher`, `ForwardEvent`, the subscribe in `Watch`. About 90 lines, less than the parts it removes.

## Open questions

| # | Question | Opinion |
|---|---|---|
| Q1 | Subscribe objects (the watched presenters) or event types of a scope (each handler of the scope)? | Objects. The view knows what it shows. A type subscription delivers to module handlers in other scopes again |
| Q2 | Does one presenter error in the origin scope belong in the publish result? | Yes, it is the broadcast rule. No publisher reads the result today. If a request must not fail on a view error, the request handler ignores the result |
| Q3 | A filter for each client (the user) | In the presenter first. A `Subscribe(..., filter)` overload if many presenters repeat it |
| Q4 | `LocalHost` and `ConsoleHost` make one scope for each operation, so a Unity screen or a test has no long scope | Out of this topic: a `host.OpenSession()` (spike K2) gives one long scope. The event model does not change |
| Q5 | A Blazor prerender scope subscribes and ends | Subscribe in `OnAfterRender(firstRender)`, or end the subscription with the scope (`Subscriptions` listens to the dispose of the scope) |
| Q6 | Keep `AfterHandled` in the pipeline builder? | Remove it if the presenters were its only user. It is a type-specific branch in a generic pipeline |
| Q7 | Do hooks of the origin need to see that a forward happened? | No. `ForwardEvent` is an after step with a low priority, after the hooks |
