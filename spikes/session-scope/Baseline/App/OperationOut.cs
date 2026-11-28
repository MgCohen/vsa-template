namespace Baseline;

public sealed class OperationOut {
    readonly object gate = new();
    readonly List<Subscription> subscriptions = [];

    public int Count { get { lock (gate) { return subscriptions.Count; } } }

    public IDisposable Subscribe(IServiceProvider scope, Func<Func<Task>, Task> invoke, Action delivered) {
        var subscription = new Subscription(this, scope, invoke, delivered);
        lock (gate) { subscriptions.Add(subscription); }
        return subscription;
    }

    internal void Out<TEvent>(TEvent e, IServiceProvider from) {
        Subscription[] now;
        lock (gate) { now = [.. subscriptions.Where(s => s.Scope != from)]; }
        foreach (var s in now) {
            _ = s.Invoke(async () => {
                await s.Scope.GetRequiredService<Bus>().Publish(e, withOut: false);
                s.Delivered();
            });
        }
    }

    void Remove(Subscription s) { lock (gate) { subscriptions.Remove(s); } }

    sealed record Subscription(OperationOut Owner, IServiceProvider Scope, Func<Func<Task>, Task> Invoke, Action Delivered)
        : IDisposable {
        public void Dispose() => Owner.Remove(this);
    }
}

public sealed class OutHandler<TEvent>(OperationOut hub, IServiceProvider scope) : IEventHandler<TEvent>, IOutHandler {
    public Task Handle(TEvent e) {
        hub.Out(e, scope);
        return Task.CompletedTask;
    }
}
