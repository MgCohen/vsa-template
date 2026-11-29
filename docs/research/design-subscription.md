# Design: subscription and handler discovery

Status: design discussion, not adopted. Date: 2026-11-29.

Scope: how an event reaches the presenters of the same client (layer 1: the same DI scope, for example one Blazor circuit) and of the other clients of the same process (layer 2: another tab, another Unity screen). Layer 3 (other processes) is out of scope.

Inputs: main (`packs/Vsa/Kernel/Presenters/`, `docs/presenter-events.md`), the spike PR #427 (`spikes/session-scope/REPORT.md`, `spikes/session-scope/Baseline/`) and PR #428 (`Session`, `Sessions`, `SessionRunner`, `TrackPresenters`, `HandlersFrom<SessionPresenters>`).

## Recommendation

1. The unit of a subscription is the client, not the presenter. A client is one scope with one dispatcher. The client edge opens it (`PresenterWatcher`, the Unity shell, the test). The end of the scope closes it.
2. The presenter pipeline delivers to each open client: inline in the origin client, and posted to the dispatcher of each other client. A scope that is not an open client gets no presenter delivery, also from its own publish.
3. In an open client, the delivery resolves the presenters of the event in that scope. If a presenter does not exist yet, the resolve makes it. Drop the rule "a delivery does not make a presenter". Then no tracking is necessary: no kernel hook, no descriptor rewrite, no handler source.
4. Keep the `Presenter` base as the selector of the presenter pipeline, and `IntegrationEventHandler<>` as the selector of the module pipeline. Do not select handlers by the bare interface.
5. Fix the silent miss of the spike in another way: register each class that implements `IHandler<T>`, and stop the start if no pipeline selects a handler class.

The result is #428 without its tracking parts. It is also the baseline of the spike, with two differences that layer 2 needs: the other clients run only the presenters (not the module handlers), and the origin scope runs its presenters only if it is an open client.

## 1. Who subscribes to what, and when

### The three models

| | (a) Baseline: scope handlers + edge subscription | (b) Self-subscribing handlers | (c) #428 tracking |
|---|---|---|---|
| In the origin scope | `scope.GetServices<IEventHandler<T>>()`, inline | Each handler that subscribed, inline | The presenters that the session tracked, inline if the session is idle |
| In other scopes | Only scopes that subscribed at the edge, with their dispatcher | Each handler that subscribed, through the dispatcher of its scope | Each open session, through its queue |
| Who subscribes | The client edge (the page): `Out.Subscribe(scope, InvokeAsync, render)` | The handler, in its constructor | The edge opens the session. A kernel hook adds each presenter to its session when DI makes it |
| What a subscription holds | A scope and a dispatcher | One instance and its event types | A session and its list of presenter instances |
| A handler that does not exist yet | Made by the resolve | Gets nothing until something makes it | Gets nothing (`ADeliveryDoesNotMakeAPresenter`) |
| Unsubscribe | `Dispose` of the subscription (the page) | `Dispose` of the handler (the end of the scope) | `Session.Close`, `Dispose` of the scope |

### The cases

| Case | (a) | (b) | (c) |
|---|---|---|---|
| Many handlers of one event | `GetServices` gives each | Each subscribes | Each tracked instance of the route |
| One presenter, many event types | One forward for each interface, one scoped instance | One subscription for each type, or one for the instance with a type test | `Find` by the closed type |
| Open generic `Foo<T>` | Closed by DI or by `OpenDescriptors` at compose | The closed instance subscribes for its `T` | The closed type is in the route. `Find` matches it |
| A handler of a base event (`Base`, event `Derived`) | Only with a variant interface or the route of the pipeline | Needs the same matching as the pipeline | The pipeline route does it |
| A handler that does not exist yet | Made | Missed | Missed |
| A scope that is not a client (HTTP `/api`, `LocalHost` operation) | Its presenters are made and run (see section 3) | Its presenters subscribe and get events until the scope ends | Gets nothing: the session is not open |
| Unsubscribe at the end of the scope | Only if the edge disposes it. A scoped subscriber that DI disposes is safer | DI disposes the scoped presenter. A presenter resolved from the root never unsubscribes | DI disposes the session |

### The race

The race of #428 comes from its target set. A delivery goes to "the presenters that exist". So the result depends on the time of the resolve: a presenter that the view resolves after an `await` misses the events of that time. The kernel hook (`ConfigureAfterModules`, `TrackPresenters`) and the handler source (`IHandlerSource`, `HandlersFrom<SessionPresenters>`) exist only to compute that set.

If the target set is "the presenter classes of the event, in each open client", the existence of an instance does not change the result. One race stays, and it is not a framework race: a client that opens after an event does not get that event. The rule for it is the usual rule of each subscription: open first, then load the state.

Model (b) has the same target set as (c), so it has the same race. It only moves the tracking from a kernel hook to the presenter. It also needs a new constructor parameter on `Presenter`, because a scoped service cannot reach the presenter in another way. Keep (b) as the fallback if section 3 decides that a delivery must not make a presenter (see "Fallback" below).

### The answer

Model (a) at the edge, with the presenter pipeline as the selector:

- The client edge subscribes the scope, one time. It does not subscribe each presenter or each event type.
- In the scope of an open client, the pipeline route selects the handlers by type (the same `HandlersOf(typeof(Presenter))` as today). This covers many handlers, many event types, open generics and base events with no new code.
- The end of the scope closes the client (`Client` is scoped and `IDisposable`, so DI disposes it).

## 2. Handler discovery

### Today

- A pipeline selects its handlers by a base: `HandlersOf(typeof(IntegrationEventHandler<>))` for the module handlers, `HandlersOf(typeof(Presenter))` for the presenters (`Pipeline.HandlersOf`, `framework/Kernel/Messages/Pipeline/Pipeline.cs:86`).
- `HandlersOf` reads `AppTypes.Implementations`, and that list has only `[AutoRegister]` types (`AppTypes.Registered`, `framework/Kernel/Scan/AppTypes.cs:44`; `MarkedTypes.IsAutoRegistered`). The bases carry the marker. `IIntegrationEventHandler<T>` and `IHandler<T>` do not.
- So a class that implements only `IIntegrationEventHandler<T>` is never called, with no message. This was the first failure of the spike.
- The senders also select by the base: `InProcessCommandSender` asks for `typeof(CommandHandler<,>)`, `InProcessRequestSender` for `typeof(RequestHandler<,>)` (`PipelineDefinition.Selects`).

### Option A: any class that implements the interface

The change, part by part:

| Part | Change |
|---|---|
| `AutoRegistration`, `MarkedTypes` | `IsAutoRegistered` is also true for a concrete class that implements `IHandler`. Or put `[AutoRegister]` on `IHandler<T>`, but then `Umpire.Messages.Contracts` must reference `Umpire.Markers`. The forwards stay: only the marked bases and interfaces get one |
| `AppTypes` | No change. `Registered` and `OpenRegistered` now have each handler class |
| `Pipeline.HandlersOf` | No change for the interface: `ClosedBase.InterfaceOf` already matches `IIntegrationEventHandler<>`. But the module pipeline then also selects each presenter. It needs an exclusion, for example `HandlersOf(typeof(IIntegrationEventHandler<>)).Except(typeof(Presenter))` |
| `OpenDescriptors` | No change. `IDispatchClose.ClosedServices` already has `IHandler<>`, and `CloseOverDeclaredMessages` reads `OpenRegistered` |
| Senders | `Pipelines.For(handlerBase, message)` selects by the base. A plain-interface command handler is not found by `ICommandSender`. Only the generic hub (`IMessageHub.SendAsync(object)`) finds it. This is the topic of the "one generic bus" session |

What the VSA rules keep and lose:

- The engine binds a type by its folder (`Presenters/`, `Slices/<Slice>/`), not by its base. So `Has<Handlers>()`, `Takes<Contracts.Requests>()`, `OfOneKind()` and the use rules (`UMP020101`) do not change. No code rule (`engine/App/Features/CodeCheck/`) reads `IntegrationEventHandler` or `Presenter`.
- Lost: the rule "a class has one base class, so a presenter is never a module handler" (`docs/presenter-events.md`). With the interface only, one class can be a module handler and a presenter. The runtime then runs it twice: one time in the module pipeline, one time in each client. A place rule can give it back (a type that implements `IIntegrationEventHandler<>` and is in `Presenters/` must inherit `Presenter`), but that is a new rule for an old guarantee.
- Lost: the base as the meaning of the role. Today the base says "module handler" or "presenter", and the pipeline reads it. With the interface only, the role is in the folder, and the runtime does not know the folder.

### Option B: keep the bases, register each handler, check each handler

- `AppTypes.Registered` also takes each concrete class that implements `IHandler` (one line in `MarkedTypes.IsAutoRegistered`). Then a plain handler is scoped, with one instance in each scope. Without this, `PipelineRun.Resolve` (`ActivatorUtilities.GetServiceOrCreateInstance`) makes a new instance for each call, and a plain presenter is silently a new object.
- At the start, each registered `IHandler` class that no pipeline selects stops the start with a message: "`X` implements `IIntegrationEventHandler<NoteCreated>`, and no pipeline takes it. Inherit `IntegrationEventHandler<NoteCreated>` (a module handler) or `Presenter` (a presenter)." The check is one pass over `Pipelines` and `AppTypes.Registered` when `Pipelines` is built.
- The bases stay the selectors of the pipelines and of the senders. No exclusion is necessary.

### The answer

Option B. The selection by base is not the cause of the problem of the spike. The cause is the silent miss, and B removes it. Layer 2 needs a selector between "runs one time in the origin" and "runs in each client" in each design. The `Presenter` base is already there, and it carries `Changed`, `Run` and `OpState`. Option A needs a second selector (an exclusion or a folder rule) to get back to the same place.

## 3. "A delivery must not make a presenter"

Main makes a presenter on a delivery today (`docs/presenter-events.md`, Rules: "If a presenter does not exist yet in that scope, the resolve makes it"). Only #428 adds the rule against it. The question is in two parts.

### A scope that is not a client (HTTP request, `LocalHost` operation, console)

If the origin scope always runs its presenters (the baseline), a publish in an `/api` request scope makes each presenter of the event in that scope. What then happens:

| Effect | Real? |
|---|---|
| Cost: one constructor for each presenter class of the event, and the services in its constructor, for each publish | Yes. It grows with the number of presenter classes, not with the number of clients. On a server with many `/api` calls it is pure waste |
| Wrong data | No. Nothing reads the presenter, and DI disposes it at the end of the request |
| A side effect | Only if the constructor does work (sends a request, starts a timer, subscribes). The rule "a presenter constructor does not send requests" already exists |
| An error | A presenter constructor that needs a service of a client (for example a Blazor `NavigationManager`) throws in a request scope. The event pipeline is then accepted, and the presenter pipeline logs an error for each publish. This is the strongest reason |
| A presenter in the scope of a module command | The same as an `/api` request: made and dropped |

So the requirement is real here, but as "a scope that is not a client gets no presenter delivery". It is not about the existence of a presenter. The gate is the open client, one check in the runner.

### A scope that is an open client (circuit, Unity screen, test)

| Effect | Real? |
|---|---|
| Cost | One instance for each presenter class of the event, one time in the life of the client. Small |
| Partial state: a presenter that an event made has only that event, not the loaded state | Yes, if the view later shows it and does not load. The fix is the usual one: the view loads when it opens, and a load replaces the state. Today the same thing happens on main |
| A presenter that no view shows gets events | This is the current rule ("each presenter of a live scope gets its events, also when no view shows it"). Unity and the tests use it |

So the requirement is not real here. Drop it.

### Fallback

If the owner keeps the rule, use model (b) and not the tracking of #428: `Presenter(PresenterServices services)`, where `PresenterServices` (scoped) gives `IRequestSender` and adds the presenter to the `Client` of its scope. This removes the kernel hook, `TrackPresenters`, `IHandlerSource` and `HandlersFrom`, and keeps one list in `Client`. The cost is a change of the constructor of each presenter.

## 4. Minimal design

### Parts

| Part | Lifetime | Job |
|---|---|---|
| `Client` | Scoped | The client edge of one scope. `Open(dispatch)` adds it to `Clients`. It keeps the order of the deliveries to it. Its `Dispose` (the end of the scope) removes it |
| `Clients` | Singleton | The open clients. One lock and one list |
| `ClientsRunner` | The runner of the presenter pipeline | Inline in the origin client. Posted to each other client |
| The presenter pipeline | — | `HandlersOf(typeof(Presenter))`, `CallsPresenters()`, `ValidatorsOf(typeof(PresenterValidator<>))`, `Runner<ClientsRunner>()`. The same as main except the runner |

`Client` is the `Session` of #428 with a smaller job. The name says the layer: "the same client", "the other clients".

### Code

```csharp
namespace Umpire.Vsa.Presenters;

public sealed class Client : IDisposable {
    readonly Clients clients;
    readonly object gate = new();
    Func<Func<Task>, Task> dispatch = work => work();
    Task last = Task.CompletedTask;

    public Client(IServiceProvider services, Clients clients) {
        if (ReferenceEquals(services, clients.RootServices)) {
            throw new InvalidOperationException(
                "Client was resolved from the root provider, so it stays open until the app stops. "
                + "Resolve it in a scope, and dispose that scope at the end of the view.");
        }
        Services = services;
        this.clients = clients;
    }

    internal IServiceProvider Services { get; }

    public Task Idle {
        get {
            lock (gate) {
                return last;
            }
        }
    }

    public void Open(Func<Func<Task>, Task>? dispatcher = null) {
        if (dispatcher is not null) {
            dispatch = dispatcher;
        }
        clients.Add(this);
    }

    public void Dispose() => clients.Remove(this);

    internal bool IsOpen => clients.Contains(this);

    internal void Post(Func<Task> delivery) {
        lock (gate) {
            last = last.ContinueWith(_ => dispatch(delivery), TaskScheduler.Default).Unwrap();
        }
    }
}
```

```csharp
public sealed class ClientsRunner(Clients clients, ILogger<ClientsRunner> logger) : IRunner {
    public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
        foreach (var client in clients.Now()) {
            if (ReferenceEquals(client.Services, envelope.Services)) {
                await DeliverAsync(client, envelope, run);
            } else {
                client.Post(() => DeliverAsync(client, envelope.InScope(client.Services), run));
            }
        }
    }

    async Task DeliverAsync(Client client, Envelope envelope, Func<Envelope, Task> run) {
        if (!client.IsOpen) {
            return;
        }
        // the error and cancel handling of LiveScopesRunner.RunInAsync, unchanged
    }
}
```

```csharp
public static IServiceCollection AddPresenters(this IServiceCollection services, AppTypes types) {
    EnsureEachPresenterIsScoped(types.Implementations(typeof(Presenter)));
    services.AddSingleton<Clients>();
    services.AddScoped<Client>();
    services.AddPipeline(new PipelineBuilder<IntegrationEvent>()
        .HandlersOf(typeof(Presenter))
        .CallsPresenters()
        .ValidatorsOf(typeof(PresenterValidator<>))
        .Runner<ClientsRunner>());
    return services;
}
```

The edges:

```csharp
// PresenterWatcher (Blazor)
void OpenTheClient() => Services.GetRequiredService<Client>().Open(work => InvokeAsync(work));

// Unity shell: one scope for each screen
var scope = services.CreateAsyncScope();
scope.ServiceProvider.GetRequiredService<Client>().Open(work => mainThread.RunAsync(work));

// a test
await using var scope = services.CreateAsyncScope();
var client = scope.ServiceProvider.GetRequiredService<Client>();
client.Open();
// publish in another scope, then
await client.Idle;
```

Discovery (option B), in `MarkedTypes`:

```csharp
public static bool IsAutoRegistered(Type type) =>
    type is { IsClass: true, IsAbstract: false }
    && (Marker(type, AutoRegisterName) is not null || typeof(IHandler).IsAssignableFrom(type));
```

and one start check in `Pipelines` (sketch):

```csharp
var selected = definitions.Select(Instance).SelectMany(p => p.SelectedHandlers).ToHashSet();
var missed = types.Registered().Where(t => typeof(IHandler).IsAssignableFrom(t) && !selected.Contains(t)).ToList();
if (missed.Count > 0) {
    throw new InvalidOperationException(/* names each class and the bases that select it */);
}
```

### The behavior

| Question | Answer |
|---|---|
| The origin client: event or response first? | Event first, always. The delivery is inline |
| Another client: when? | After the publish, on its dispatcher, in the order of the publishes |
| Does a publish wait for another client? | No. Two clients that publish to each other cannot deadlock |
| Which thread runs the presenters of client Y? | The dispatcher of Y. Client X never runs the presenters of Y |
| A scope that is not an open client? | No presenter delivery, also from its own publish. The module handlers run as today |
| A presenter that does not exist yet in an open client? | The delivery makes it |
| The end of a client? | DI disposes `Client`. `IsOpen` stops the next deliveries. A posted delivery that starts after the end does nothing |

### What it removes

From main:

| Part | Lines | Replaced by |
|---|---|---|
| `LiveScopes` | 32 | `Clients` (about the same, without `IsLive` by scope) |
| `PresenterScope` with `DeliverInTurnAsync` and "the flow that runs the queue" | 52 | `Client` with one chain of tasks on its own dispatcher |
| `LiveScopesRunner` | 39 | `ClientsRunner` (the same error handling, a new loop) |
| `PresenterWatcher.MakeTheScopeLive` | 1 | `OpenTheClient` with the dispatcher |
| The doc rules on "busy or idle", on "the flow of circuit X runs the presenters of Y", and on the thread of a delivery | about 6 rules | 2 rules: the origin is inline, the others are on their dispatcher |

From #428:

| Part | Why it can go |
|---|---|
| `Kernel.ConfigureAfterModules`, `Kernel.InstallAfterModules`, the new line in `AppHost.Compose` | No tracking |
| `TrackPresenters` (the rewrite of each presenter descriptor) | No tracking |
| `IHandlerSource`, `PipelineBuilder.HandlersFrom`, `PipelineDefinition.HandlerSource`, `MessageRoute.HandlerSource`, the branch in `PipelineRun.HandleAsync` and the new parameter of `OneOfManyAsync` | The route of the pipeline is the target set again |
| `SessionPresenters` | Same |
| `Session.Track`, `Session.Find`, the list of presenters | Same |
| `Session.IsBusy`, the `queued` counter, the "wait only if idle" case of `SessionRunner` | The origin is inline, always |
| `Sessions.pending`, `Track`, `Untrack`, `IdleAsync` | `Client.Idle` (the last task of the chain) for the tests |
| The test `ADeliveryDoesNotMakeAPresenter` | It becomes `ADeliveryInAnOpenClientMakesThePresenter` |

What stays from #428: `Session.Open(dispatcher)` (as `Client.Open`), the chain of tasks, the open check in the runner, `LocalHost.OpenSession` for Unity and the tests (not in this topic).

The net: the framework (`framework/Kernel/`) gets no change for layers 1 and 2, except the discovery fix (option B). All new code is in `Umpire.Vsa.Presenters`, and it is smaller than main.

## Open questions

| # | Question | Options | Opinion |
|---|---|---|---|
| O1 | Is the rule "a delivery does not make a presenter" dropped? | a) drop it, gate by open client (this design); b) keep it, with self-subscription (Fallback) | a |
| O2 | A presenter handler sends a request, and its handler publishes. The origin is then inline inside a delivery to the same client | a) accept the nested delivery (Blazor has the same interleave at each `await`); b) post to the own client when a delivery runs (the `IsBusy` of #428) | a, and the doc says "make `HandleAsync` safe for a repeat". b brings back the case table of today |
| O3 | Skip a client that has no presenter for the event | a) no (each open client gets a post that does nothing); b) the pipeline does not call the runner when the route has no handler | b, if a measurement shows cost. One check in `Pipeline.RunAsync` for a broadcast pipeline with no handler |
| O4 | Where does Blazor open the client? | a) `PresenterWatcher` (today); b) a `CircuitHandler` | a. The prerender scope also opens a client, and it ends with the request. Harmless |
| O5 | One render after the full delivery (spike: "half a delivery") | a) `Changed` after each handler (today); b) a `Delivered` callback on `Client.Open` | b. Not in this topic |
| O6 | Option A (interface only) for the generic bus | Depends on the "one generic bus" session. If the senders go away, the base stops being the selector of a sender. It stays the selector of the presenter pipeline | Decide with that session |
| O7 | `PresenterValidator<>` | Keep or drop | Keep. It costs nothing in this design |
