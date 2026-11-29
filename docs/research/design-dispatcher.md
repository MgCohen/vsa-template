# Design: the dispatcher and thread affinity of presenters

Status: design note. No code change. One of five parallel design notes on how events reach presenters.

Scope: layer 1 (the same client, one DI scope, for example one Blazor circuit) and layer 2 (another client in the same process, for example another tab or another Unity screen). Layer 3 (other processes) is out of scope.

## Summary

- Thread affinity belongs to the client edge, not to the kernel. The client gives its `SynchronizationContext` when it subscribes to other clients. The kernel and the message bus know nothing about it.
- Layer 1 needs no dispatcher. A presenter handler runs inline, in the flow of the caller. In Blazor that flow is already on the circuit context.
- Layer 2 needs exactly one thing: each subscription carries the context of its client, and the delivery is `context.Post(...)`.
- Unity is the same case: the view captures `UnitySynchronizationContext` on the main thread.
- This removes the dispatcher of `Session`, the queue of `Session` and of `PresenterScope`, the origin-wait logic of `SessionRunner`, and `Sessions.IdleAsync`.

## Experiment: which context does Blazor give?

I added a probe page to a copy of the baseline app of #427 (`spikes/session-scope/Baseline/`, not committed) and drove it with Playwright. The probe captured `SynchronizationContext.Current` in three places:

1. `CircuitHandler.OnCircuitOpenedAsync` (a scoped circuit handler),
2. the constructor of a scoped service that the page injects,
3. `OnInitialized` of the page.

Then it published an event to a scoped presenter (the baseline `Bus.Publish`) from six flows, and the page called `StateHasChanged` directly (with no `InvokeAsync`) in the `Changed` handler.

Result:

```text
facts: component=RendererSynchronizationContext handler=RendererSynchronizationContext
       ctor=RendererSynchronizationContext sameCH=True sameCtor=True postAccess=True
inline:                         sc=RendererSynchronizationContext access=True   render ok
after await Task.Delay:         sc=RendererSynchronizationContext access=True   render ok
after ConfigureAwait(false):    sc=null access=False   render threw InvalidOperationException
Task.Run(publish):              sc=null access=False   render threw InvalidOperationException
Task.Run(ctx.Post(publish)), ctx from the CircuitHandler:  sc=Renderer... access=True  render ok
Task.Run(ctx.Post(publish)), ctx from the component:       sc=Renderer... access=True  render ok
```

Facts:

- All three capture points give the same object: the `RendererSynchronizationContext` of the circuit. A post to it runs with dispatcher access.
- A publish in the flow of a UI event stays on the circuit context, also after an `await`. The Umpire pipeline has no `ConfigureAwait(false)` (only `LocalRequests` has one), so it keeps the context.
- A publish from `Task.Run`, or after a `ConfigureAwait(false)` in app code, runs off the circuit. Then the presenter changes its state on a pool thread while the renderer can read it, and `StateHasChanged` throws.

## 1. Where thread affinity lives

| Option | Who knows the context | Works for | Cost | Verdict |
|---|---|---|---|---|
| A. Kernel dispatcher per session (#428: `Session.Open(dispatcher)`, `EnqueueAsync`) | Kernel and pack | Blazor, Unity | A session object, a queue, a hook in the view to open it, a wait for the origin | Too heavy. The kernel gets a UI concern |
| B. View base captures `SynchronizationContext.Current` at subscribe | The view only | Blazor, Unity, WPF, tests | One field in the view base | **Recommended** |
| C. Blazor `CircuitHandler` captures it | The web host | Blazor only | A web-only service; Unity needs another way | Correct (same object), but platform-specific. Use it only if a subscription must exist with no view |
| D. A scoped service captures it in its constructor | Nobody explicitly | Blazor (it worked) | Silent and fragile: the first resolve decides. A resolve from `Task.Run` captures `null` | Reject |
| E. Each view wraps its callback (`work => InvokeAsync(work)`, the baseline) | The view only | Blazor | A delegate instead of the .NET type | Same as B, but B uses the standard type, so Unity and tests need no adapter |

B is the baseline idea, with the standard .NET type. The baseline page gave `work => InvokeAsync(work)` to `OperationOut.Subscribe`. In Blazor, `InvokeAsync` posts to the same `RendererSynchronizationContext`. So B is the same behavior, with no Blazor type in the API.

Subscribe in `OnAfterRender(firstRender)`, as the baseline does, and not in `OnInitialized`. The static prerender does not call `OnAfterRender`, so a prerender scope never subscribes.

## 2. Layer 1: the same scope

Layer 1 needs no dispatcher. The event goes to the handlers of the same scope inline, in the flow of the caller, as any other event handler (the baseline `Bus.Publish`). The reasons:

- The caller is the client. In Blazor the caller is a UI event, so its flow is on the circuit context (experiment, rows 1 and 2). In Unity the caller is a `MonoBehaviour`, so its flow is on the main thread.
- Inline gives the order "event, then response" with no queue and no wait (the trace `event,response` of #427).
- A queue in the same scope only moves the work to a later turn. Then the caller needs a wait for its own delivery (the `isOrigin && !IsBusy` logic of `SessionRunner`). Inline needs neither.

A publish from `Task.Run` (or after `ConfigureAwait(false)`) in the same circuit is an error of the app code, the same error as a `StateHasChanged` from a pool thread in plain Blazor. Blazor does not fix it for the app, and Umpire should not either. Two cheap guards:

1. Document the rule: "a client sends from its own flow; background work goes back with `InvokeAsync` (Blazor) or the main thread (Unity) before it sends".
2. Optional, in the view base only: `PresenterWatcher` keeps `InvokeAsync(StateHasChanged)` for `Changed`, so the render itself never throws. The state change can still race, so the rule above stays.

I do not recommend an automatic "post to the client context if the current context differs" in the bus. It needs the bus to know the client context (back to option A), and it changes the order "event, then response" exactly in the case that is already wrong.

## 3. Unity

The Unity main thread has `UnitySynchronizationContext` as `SynchronizationContext.Current`. A Unity view (a `MonoBehaviour` of the shell or of the host package) subscribes in `OnEnable` and gives `SynchronizationContext.Current`. It disposes the subscription in `OnDisable`. A post runs in the next player loop on the main thread, in FIFO order. The kernel and the pack know nothing about Unity.

If a game wants the delivery at a fixed point of its frame (for example after its own `Update`), the shell gives its own `SynchronizationContext`: a queue that its `Update` drains. That is the same API. The same small class is the test context (below).

Edit Mode tests and batch mode: the Unity Test Framework gives a context only in `[UnityTest]`. A plain `[Test]` uses the test context below.

## 4. Minimal API

All in the VSA presenter layer (or the Views layer). No kernel change, no host change.

```csharp
namespace Umpire.Vsa.Presenters;

public sealed class ClientsOut(ILogger<ClientsOut> logger) {
    readonly object gate = new();
    readonly List<Subscription> subscriptions = [];

    public IDisposable Subscribe(IServiceProvider scope, SynchronizationContext context) {
        var subscription = new Subscription(this, scope, context);
        lock (gate) { subscriptions.Add(subscription); }
        return subscription;
    }

    internal void Out(object message, IServiceProvider from) {
        Subscription[] now;
        lock (gate) { now = [.. subscriptions.Where(s => s.Scope != from)]; }
        foreach (var s in now) {
            s.Context.Post(_ => _ = DeliverAsync(s, message), null);
        }
    }

    async Task DeliverAsync(Subscription s, object message) {
        if (s.Disposed) {
            return;
        }
        try {
            await s.Scope.GetRequiredService<IMessageHub>().SendLocalAsync(message);
        } catch (Exception e) when (!s.Disposed) {
            logger.LogError(e, "A client failed on {Event}.", message.GetType().Name);
        } catch (Exception) {
        }
    }
}
```

The view base:

```csharp
public abstract class PresenterWatcher : ComponentBase, IDisposable {
    [Inject] IServiceProvider Services { get; set; } = default!;
    [Inject] ClientsOut Out { get; set; } = default!;
    IDisposable? subscription;

    protected override void OnAfterRender(bool firstRender) {
        if (firstRender) {
            subscription = Out.Subscribe(Services, SynchronizationContext.Current!);
        }
        base.OnAfterRender(firstRender);
    }

    protected virtual void Dispose(bool disposing) {
        if (disposing) {
            subscription?.Dispose();
            Unwatch();
        }
    }
}
```

The test context (replaces `Sessions.IdleAsync`), in `Umpire.Testing`:

```csharp
public sealed class TestClientContext : SynchronizationContext {
    readonly Queue<(SendOrPostCallback, object?)> posted = new();
    public override void Post(SendOrPostCallback d, object? state) { lock (posted) { posted.Enqueue((d, state)); } }
    public void RunPosted() { while (Next() is { } p) { p.Item1(p.Item2); } }
    (SendOrPostCallback, object?)? Next() { lock (posted) { return posted.Count > 0 ? posted.Dequeue() : null; } }
}
```

`SendLocalAsync` is a placeholder for "send the event to the handlers of this scope, with no out". The out handler itself (who calls `ClientsOut.Out`, and how an event is published in the scope) is the topic of the subscription note, not of this one. This note needs only: the out step gets the scope of the publisher, and the delivery of each other client goes through its context.

Rules of the API:

- The context is required. A client with no context (a console operation, a `LocalHost` send) is not a client: it does not subscribe, so it gets no layer 2 event. A test that wants layer 2 gives `TestClientContext`.
- The order of the events of one client is the FIFO order of its context. `RendererSynchronizationContext` and `UnitySynchronizationContext` are FIFO. A presenter handler with an `await` can interleave with the next event, as two `InvokeAsync` calls do in plain Blazor. Presenter handlers should be short and synchronous.
- The delivery catches each exception. An exception that escapes a `Post` on the Blazor context ends the circuit.

## What it removes

From #428 (`claude/session-scope-presenters`):

| Part | Why it goes |
|---|---|
| `Session.dispatch`, `Session.Open(dispatcher)` | The context comes with the subscription |
| `Session.EnqueueAsync`, `queue`, `queued`, `IsBusy` | The FIFO of the context is the queue |
| `SessionRunner` origin logic (`isOrigin`, `waits`, `own`) | Layer 1 is inline, so the origin never waits for a queue |
| `Sessions.Track`, `pending`, `IdleAsync` | Tests drain `TestClientContext` |
| `PresenterWatcher.OpenTheSession(work => InvokeAsync(work))` | The view subscribes with its context |
| `LocalHost.OpenSession`, `LocalSession` (for the dispatcher part) | A local test client is a scope plus `TestClientContext` |

From main:

| Part | Why it goes |
|---|---|
| `PresenterScope.DeliverInTurnAsync`, `waitingDeliveries`, `delivering` | The FIFO of the context is the queue |
| `LiveScopesRunner` loop over all scopes for the publisher's own scope | Layer 1 is inline in the publisher's scope |

## Open questions

1. Async presenter handlers: is "short and synchronous" a guideline, or a rule (`Presenter` handlers return `Task` today)? A rule needs a check; a serial queue per client brings back a queue.
2. A web client with no view (for example a SignalR hub of the app): does it subscribe with the `CircuitHandler` context (option C), or is it not a client?
3. Should the view base subscribe in `OnAfterRender` (no prerender, but a first event can arrive before the first render ends) or in `OnInitialized` with a prerender check?
4. Does layer 2 deliver to the other scope through the full event pipeline of that scope (validators, steps) or only to its handlers? The baseline did only handlers.
