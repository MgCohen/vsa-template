namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

sealed class Bus(IServiceProvider services, Pipelines hub, ScopeContext context) : IBus, IDisposable {
    readonly object gate = new();
    Subscription[] subscriptions = [];

    internal IServiceProvider Services => services;

    internal IReadOnlyList<Subscription> Subscriptions {
        get {
            lock (gate) {
                return subscriptions;
            }
        }
    }

    public Task<Result<TResponse>> Publish<TResponse>(IMessage<TResponse> message, CancellationToken ct = default) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => hub.PublishAsync(message, this, ct));
    }

    internal Task<IMessageResult> PublishObject(object message, CancellationToken ct = default) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return OnContext(() => hub.PublishObjectAsync(message, this, ct));
    }

    public IDisposable Subscribe<THandler>() where THandler : class => Add(new Subscription(typeof(THandler), null));

    public IDisposable Subscribe(object handler) =>
        Add(new Subscription((handler ?? throw new ArgumentNullException(nameof(handler))).GetType(), handler));

    public void Dispose() {
        hub.Router.Leave(this);
        lock (gate) {
            subscriptions = [];
        }
    }

    internal IDisposable Join() => hub.Router.Join(this);

    internal Task<TResult> InOwnContext<TResult>(Func<Task<TResult>> run) {
        var target = context.Context;
        if (target is null) {
            return Task.Run(run);
        }
        var done = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        target.Post(_ => RunPosted(run, done), null);
        return done.Task;
    }

    IDisposable Add(Subscription subscription) {
        if (subscription.Handler.IsAbstract || subscription.Handler.ContainsGenericParameters) {
            throw new ArgumentException(
                $"{subscription.Handler.FullName} is abstract or open, so the bus cannot make it. Subscribe a concrete handler.");
        }
        MessageTypes.OfHandler(subscription.Handler);
        if (hub.IsRoot(services)) {
            return hub.Subscribe(subscription);
        }
        lock (gate) {
            subscriptions = [.. subscriptions, subscription];
        }
        return new Unsubscribe(() => {
            lock (gate) {
                subscriptions = [.. subscriptions.Where(s => s != subscription)];
            }
        });
    }

    Task<TResult> OnContext<TResult>(Func<Task<TResult>> run) {
        var target = context.Context;
        if (target is null || SynchronizationContext.Current == target) {
            return run();
        }
        var done = new TaskCompletionSource<TResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        target.Post(_ => RunPosted(run, done), null);
        return done.Task;
    }

    static async void RunPosted<TResult>(Func<Task<TResult>> run, TaskCompletionSource<TResult> done) {
        try {
            done.TrySetResult(await run());
        } catch (OperationCanceledException e) {
            done.TrySetCanceled(e.CancellationToken);
        } catch (Exception e) {
            done.TrySetException(e);
        }
    }
}
