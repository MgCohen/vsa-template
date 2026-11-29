# Design: scope ownership, with no session

Status: design discussion, not adopted. Date: 2026-11-29.

Topic: who owns the scope of a client, and do we need a `Session` type. Layer 1 is the same scope (one Blazor circuit, one Unity screen, one test). Layer 2 is another scope of the same process (another tab, another screen). Layer 3 (another process) is out of scope.

Sources: `main` (`packs/Vsa/Kernel/Presenters/`), the spike PR #427 (`spikes/session-scope/REPORT.md`, `Baseline/`), and PR #428 (`Session`, `Sessions`, `SessionRunner`, `LocalSession`).

## Recommendation

- Keep "scope" as the only concept. Drop `Session`, `Sessions` and the presenter tracking of #428.
- A client keeps one scope. The client is the owner: it makes the scope, and it disposes the scope.
- A scope that wants the events of other scopes says so with one call: `scope.Listen(dispatcher)`. The singleton list holds plain pairs: a scope and its dispatcher.
- The one thing that a scope needs besides itself is a **dispatcher**: the thread or the context of its client. All work of a client scope runs on it. This gives one answer to the order and the thread questions.
- `LocalHost` keeps one scope, as each other client. It makes the scope at `Start` and disposes it at `Dispose`. Each send runs in it, on the dispatcher of the host. No new type.
- `CompileHost` stops being a `LocalHost`: the compile entry is a server with one scope for each call, as `/api`.
- A unit of work is a sibling scope with no link to its client. Its events reach the client scope by the normal layer 2 path.

## 1. Hosts and their scopes today

| Host | Scope | Long-lived client? | Breaks "the client keeps one scope"? |
|---|---|---|---|
| Blazor circuit (`WebHost`) | One circuit scope. Pages, presenters and `IRequestSender` resolve in it | Yes | No. It already works |
| `WebHost` `/api` (`HttpApi.cs`) | One request scope for each call | No | No. A call is one-shot. No presenter lives there |
| `ConsoleHost` (`ConsoleHost.cs:80`) | One scope for the one operation of the process | No | No. One-shot |
| Unity with its own container (`host.Compose`) | The shell makes a scope for each screen | Yes | No. Presenters send with `IRequestSender` of that scope, so all work stays in it |
| `LocalHost` (`LocalHost.cs:38`, `:49`) | One new scope for each `Send` | Yes | **Yes.** A caller outside the app (a test, a Unity shell that uses the transport) can not keep a scope. Fix: `LocalHost` keeps one scope |
| `VsaUnitTest` | `Handle` goes through `LocalHost` (a new scope each time). `Send` makes its own scope. `Provider` is the root | Yes (one test) | **Yes.** A presenter test can not see the events of its own requests |
| `CompileHost` (engine) | `LocalHost`, a new scope for each stage | No: one call for each stage, on many threads | No, today. It needs a scope for each call (`OperationLog` is scoped), so it leaves `LocalHost` |

Fact: code inside the app never has this problem. A presenter gets `IRequestSender` from its own scope, so the handler runs in that scope. Only a transport that enters the app from outside makes new scopes. `LocalHost` is our own transport, so we fix it, and do not add a second form beside it.

### Host change: `LocalHost` keeps one scope

`LocalHost` is our own transport, so we change it to the rule of the other clients: one host, one scope. There is no `OpenScope`, no `LocalScope` and no `LocalSession`.

```csharp
public class LocalHost : AppHost {
    AsyncServiceScope? scope;
    readonly SerialDispatcher dispatcher = new();

    public IServiceProvider Services => scope?.ServiceProvider ?? throw LocalHostApps.NotRunning(GetType().Name);

    public override void Start(IServiceProvider services, AppStop stop) {
        scope = services.CreateAsyncScope();             // the one scope of the client
        Services.Listen(Dispatcher);                     // VSA: only if the kernel adds presenters (see below)
    }

    protected virtual IScopeDispatcher Dispatcher => dispatcher;   // Unity: the main-thread context

    internal Task<IMessageResult> SendMessageAsync(object message, CancellationToken ct) =>
        dispatcher.RunAsync(() => Services.GetRequiredService<IMessageHub>().SendAsync(message, ct));

    public override void Dispose() {
        // wait for the sends, as today, then dispose the scope, then the root
    }
}
```

- Each `host.SendAsync` runs in the one scope, on the dispatcher of the host. So the sends of one client run one after the other. Two sends of a test do not overlap in a scope that is not thread-safe.
- `LocalHost` is in the kernel and knows no VSA. So the host does not call `Listen` itself. The kernel of the pack does: `VsaKernel` registers a start step (or the host gives its dispatcher as a service, `IScopeDispatcher`, and the VSA presenter code calls `Listen` on the first presenter delivery). This detail is open.
- `HostWork.MarkCurrentFlow`, the converter check and the wait for the sends at `Dispose` stay.
- A second client scope in the same process (layer 2 in a test) is a second app with its own host, or a scope from `host.Services.GetRequiredService<IServiceScopeFactory>()` that calls `Listen`.

### Consequence: `CompileHost` is not a client

`CompileHost` is a `LocalHost` today. With one scope it breaks:

- The compiler runs the analyzer on many threads (`EnableConcurrentExecution`), and one static host serves each compilation of the compiler process (`CompileApp`).
- `OperationLog` and `RunOptions` are scoped (`OperationsPlugin.cs:12`). With one scope, the findings of all projects and all threads go to one list, with no lock.

The compile entry is a server, not a client: each call is a separate job, as an HTTP request of `/api`. So:

| Option | Change | Opinion |
|---|---|---|
| a) `CompileHost : AppHost`, its own host with one scope for each call. It copies the send of `LocalHost` today (about 30 lines: the converter check, `HostWork`, the wait for the sends at `Dispose`) | Engine only | **Yes.** Each host then has one scope rule: `LocalHost` is a client (one scope), `CompileHost` is a server (one scope for each call, as `/api`) |
| b) `LocalHost` with a switch, for example `ScopePerSend = true` | Kernel | Works, and has no copy. But `LocalHost` then has two modes, and `Listen` and the dispatcher mean something in one mode only |
| c) The engine makes the state of a job explicit: the job handler makes its `OperationLog` and `RunOptions`, and gives them to its operations. `CompileHost` stays a `LocalHost` with one scope | 13 engine files | Later, if at all. The handlers are scoped too, so one scope on many threads also needs stateless handlers |

The user is fine with a or b. Opinion: a. If the copy grows, move the shared send into an internal helper of the kernel, not into a mode of `LocalHost`.

`ConsoleHost` (one scope for the one operation of the process) and `WebHost` `/api` (one scope for each HTTP call) already follow the rule: the process, or the call, is the client.

### Other users of `LocalHost`

| User | Effect |
|---|---|
| `VsaUnitTest` | Good. `Handle` runs in the one scope of the test. `Send` uses the same scope in place of its own `CreateScope`. `Provider` becomes the scope, so a test resolves its presenter there and sees the events of its own requests |
| `TestLocalHost` (`tests/Composition.Tests`) and `TestToolHost` (`tests/Cli`) | Check each test that depends on a new scope for each send. The handlers are scoped, so a handler with state now keeps it between sends |

## 2. Can we drop the `Session` type?

Yes. Three things need state for each scope. None of them needs a public type.

| Need | Why | Where it goes |
|---|---|---|
| The end of the scope | A disposed scope must get no more deliveries | An internal scoped slot, made by `Listen`. The DI container disposes it with the scope, and its `Dispose` removes the pair from the list. A delivery checks the pair before it runs |
| The dispatcher | A delivery from another scope must not run at the same time as the work of the client | Stored in the pair |
| The order of deliveries | A burst of events must arrive in order | The dispatcher runs posts in order. Blazor `InvokeAsync` and the Unity main thread do this already. `SerialDispatcher` does it for a client with no context |

Things that we do **not** need:

- `Session.Open` and `Close`: `Listen` and the end of the scope.
- Presenter tracking (`Session.Track`, `Find`, `SessionPresenters`, `HandlersFrom`, `IHandlerSource`, `TrackPresenters`, `Kernel.ConfigureAfterModules`): a delivery resolves the presenters of the event in the scope, as `main` does. A scoped presenter is cheap. If a later design wants "only the presenters that exist", it is a separate decision (see open questions).
- `IsBusy` and "the flow that runs the queue": the dispatcher replaces them.

The public surface:

```csharp
public interface IScopeDispatcher {
    bool IsCurrent { get; }               // true if the caller already runs on this dispatcher
    void Post(Func<Task> work);           // runs later, in order, never waits
}

public static class ScopeListening {
    public static void Listen(this IServiceProvider scope, IScopeDispatcher dispatcher);
}
```

Internal: `Listeners` (singleton list of `(IServiceProvider Scope, IScopeDispatcher Dispatcher)`), `ListenSlot` (scoped, removes the pair at the end of the scope), `ListenersRunner` (the runner of the presenter pipeline), and `SerialDispatcher`.

## 3. Unit of work

Microsoft DI has no child scope. `CreateScope()` on a scope makes a sibling of the root.

| Option | Cost | Opinion |
|---|---|---|
| a) No unit. All work runs in the client scope | None. A long-lived `DbContext` is a risk, but Blazor Server has the same risk today | The default |
| b) A sibling scope with no link | None. The client scope listens, so the events of the unit reach it as events of another scope: posted to its dispatcher, after the current work | **Yes, for a short unit** |
| c) A sibling scope that joins its parent (`SessionSlot.Join` of the spike) | A parent link, a forward, a rule that the end of a unit does not close the parent | No. It brings back the session |
| d) A container with child scopes (Autofac) | A new dependency, and Unity vendors each DLL | No |

For a resource that must be short (a `DbContext`), the infrastructure takes a factory (`IDbContextFactory<T>` or `IFactory<T>`) inside the handler. The scope stays long.

With option b, the module event handlers of the unit run in the unit scope, one time. Only the presenters of the client get the event later. The response of the unit can come before the event. The rule is the same as for each other scope.

## 4. Concurrency in one long-lived scope

Scoped services are not thread-safe. Three sources of concurrent work in one scope:

| Source | Answer |
|---|---|
| A delivery from another scope | It goes to the dispatcher of the scope. It never runs on the thread of the publisher. This removes the rule of `main` "the flow of circuit X can run the presenters of circuit Y" |
| The own work of the client (two clicks, two awaits) | The client runs on its dispatcher (Blazor circuit, Unity main thread). Work interleaves at `await`, as in each UI. `LocalHost` runs each send on its `SerialDispatcher`, so two sends of a test do not overlap |
| Code that leaves the dispatcher (`Task.Run`, `ConfigureAwait(false)` in app code) and then publishes | The runner sees `IsCurrent == false` for the own scope, so it posts the delivery and does not wait. The presenters still run on the dispatcher |

The rule for the runner:

```text
for each listener (scope, dispatcher):
  if scope is the scope of the publish and dispatcher.IsCurrent: run inline, and the publish waits
  else: dispatcher.Post(delivery), and the publish does not wait
```

Thus a publish never waits for another dispatcher, so two scopes can not deadlock. In the usual case (a presenter sends a request on its dispatcher), the event comes before the response, as in the spike. In all other cases the response can come first. Make `HandleAsync` safe for a repeat, as today.

The bus keeps the context: the pipeline code has no `ConfigureAwait(false)` (only `LocalHost` and `LocalRequests` have it, after the hub returns). Keep it so, else a send on the Unity main thread leaves the main thread.

Parallel tests: each test has its own app and scope, so no change. A test that wants parallel work in one test uses a unit scope (option b).

`LocalHostApps.Send` blocks. On a dispatcher with a context (the Unity main thread), a blocking send can deadlock if a delivery must post to the same thread first. Keep the blocking `Send` for a client with no context only, or remove it.

## 5. Minimal design

```csharp
sealed record Listener(IServiceProvider Scope, IScopeDispatcher Dispatcher);

public sealed class Listeners {                              // singleton, internal members
    readonly object gate = new();
    readonly List<Listener> all = [];
    internal Listener Add(IServiceProvider scope, IScopeDispatcher dispatcher) { ... }
    internal void Remove(Listener listener) { ... }
    internal bool Has(Listener listener) { ... }
    internal Listener[] Now() { ... }
}

sealed class ListenSlot(Listeners listeners) : IDisposable {  // scoped
    Listener? listener;
    internal void Listen(IServiceProvider scope, IScopeDispatcher dispatcher) =>
        listener ??= listeners.Add(scope, dispatcher);
    public void Dispose() { if (listener is not null) listeners.Remove(listener); }
}

public sealed class ListenersRunner(Listeners listeners, ILogger<ListenersRunner> logger) : IRunner {
    public async Task RunAsync(Envelope envelope, Func<Envelope, Task> run) {
        foreach (var listener in listeners.Now()) {
            var own = ReferenceEquals(listener.Scope, envelope.Services);
            var delivery = own ? envelope : envelope.InScope(listener.Scope);
            if (own && listener.Dispatcher.IsCurrent) {
                await DeliverAsync(listener, delivery, run);
            } else {
                listener.Dispatcher.Post(() => DeliverAsync(listener, delivery, run));
            }
        }
    }
    // DeliverAsync: the "is it still listening" checks and the logs of LiveScopesRunner today.
}
```

The dispatchers:

| Client | Dispatcher | Given by |
|---|---|---|
| Blazor circuit | `InvokeAsync` of the circuit (`Dispatcher.CheckAccess` for `IsCurrent`) | `PresenterWatcher.Watch` calls `Services.Listen(...)`, in place of `MakeTheScopeLive` |
| Unity screen | The main thread `SynchronizationContext` (`IsCurrent`: `SynchronizationContext.Current == context`) | The shell, one time, when it makes the scope |
| Test, `LocalHost` caller | `SerialDispatcher`: a chain of tasks, `IsCurrent` by an `AsyncLocal` flag, and `IdleAsync()` | `LocalHost`, one for the host |

`SerialDispatcher` is about 30 lines. It replaces the queue of `PresenterScope`. The difference: its own chain runs the work, not the flow of whichever publish found the scope idle.

`VsaUnitTest` has one host, so one scope, for each test. `Handle` and `Send` run in it, and `Provider` is that scope. A test of another scope makes a second scope from `IServiceScopeFactory`, calls `Listen`, and awaits `IdleAsync()`.

No change: `WebHost` `/api`, `ConsoleHost`, `IRequestSender`, the hub, `Pipeline`.

## What it removes

From `main`:

| Part | Change |
|---|---|
| `PresenterScope` (52 lines), and the rule "the first resolve makes the scope live" | Removed. `Listen` is explicit, and the root check moves to `Listen` |
| The queue that the publishing flow runs | Replaced by the dispatcher of the scope |
| `LiveScopes` | Renamed `Listeners`, the same size |
| `LiveScopesRunner` | Replaced by `ListenersRunner`: the same checks, with no inline run in another scope |
| Rules in `docs/presenter-events.md` | Removed: "the flow of X runs the presenters of Y", "a publish runs the presenters of each idle live scope", the busy or idle table, and the thread rule for Unity |

From #428:

| Part | Change |
|---|---|
| `Session` (71 lines): Open, Close, Track, Find, IsBusy, queue | Removed. `Listen`, the slot and the dispatcher do its jobs |
| `Sessions` (68 lines) | Replaced by `Listeners`. `IdleAsync` moves to `SerialDispatcher` (one for each scope, not one for the app) |
| `SessionPresenters`, `HandlersFrom`, `IHandlerSource`, the changes to `PipelineRun`, `PipelineBuilder`, `PipelineDefinition`, `MessageRoute` | Removed. No kernel pipeline change |
| `TrackPresenters` and `Kernel.ConfigureAfterModules` | Removed. No kernel change |
| `LocalSession`, `OpenSession`, `SendInSessionAsync`, `SendOperationInSessionAsync` | Removed. `LocalHost` itself keeps the one scope |

The kernel change is then `LocalHost` with one scope (and less code: no `CreateScope` for each send). The engine change is `CompileHost : AppHost` with a scope for each call. The rest is in the VSA pack.

## Open questions

1. Deliver to all presenters of the event in a listening scope (they are made on demand), or only to the presenters that exist? This design says "all", to keep the pipeline as it is. The selection of presenters is a separate topic.
2. Does a scope listen to its own events only through the runner, or also when it does not call `Listen` (for example a unit scope with presenters)? This design says: a scope that does not listen gets no presenter delivery, as in `main`.
3. The dispatcher of a Blazor circuit: from the first `PresenterWatcher` (as the spike), or from a `CircuitHandler`. The component dispatcher is the circuit dispatcher, so the first watcher is enough, but a test must show it after that component ends.
4. A limit on the posts of a slow or dead scope (spike Q8). Opinion: a limit, then stop listening, and the view loads its state again.
5. Keep or remove the blocking `LocalHostApps.Send`.
6. Who calls `Listen` for `LocalHost`: the VSA kernel at start, or the first presenter delivery. The kernel host knows no VSA.
7. `CompileHost`: option a now (a scope for each call), option b (explicit job state) later?
8. Name: `Listen` and `Listeners`, or keep `LiveScopes` with a new `Live(dispatcher)` call.
