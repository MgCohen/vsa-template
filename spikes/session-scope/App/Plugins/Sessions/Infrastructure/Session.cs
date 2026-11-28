namespace SessionNotes.Plugins.Sessions.Infrastructure;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Events;

public sealed class Session {
    readonly SessionHub hub;
    readonly object gate = new();
    Func<Func<Task>, Task> dispatch = work => work();
    Task queue = Task.CompletedTask;
    bool closed;

    internal Session(IServiceProvider services, SessionHub hub) {
        Services = services;
        this.hub = hub;
    }

    public Guid Id { get; } = Guid.NewGuid();

    public string Kind { get; set; } = "scope";

    public IServiceProvider Services { get; }

    public bool IsClosed => closed;

    public event Action? Delivered;

    public void UseDispatcher(Func<Func<Task>, Task> dispatcher) => dispatch = dispatcher;

    public Task RunAsync(Func<Task> work) => dispatch(work);

    internal Task EnqueueAsync(Func<Task> work) {
        lock (gate) {
            var next = queue.ContinueWith(_ => dispatch(work), TaskScheduler.Default).Unwrap();
            queue = next;
            return next;
        }
    }

    internal void RaiseDelivered() => Delivered?.Invoke();

    public void Subscribe<TEvent>() where TEvent : IntegrationEvent => hub.Subscribe(this, typeof(TEvent));

    public Task<IMessageResult> SendAsync(object message, CancellationToken ct = default) =>
        Services.GetRequiredService<IMessageHub>().SendAsync(message, ct);

    public async Task<T> InUnitAsync<T>(Func<IServiceProvider, Task<T>> work) {
        using var unit = Services.GetRequiredService<IServiceScopeFactory>().CreateScope();
        unit.ServiceProvider.GetRequiredService<SessionSlot>().Join(this);
        return await work(unit.ServiceProvider);
    }

    public void Close() {
        closed = true;
        hub.Remove(this);
    }
}
