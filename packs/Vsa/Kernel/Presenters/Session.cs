namespace Umpire.Vsa.Presenters;

public sealed class Session : IDisposable {
    readonly Sessions sessions;
    readonly object gate = new();
    readonly List<Presenter> presenters = [];
    Func<Func<Task>, Task> dispatch = work => work();
    Task queue = Task.CompletedTask;
    int queued;

    public Session(IServiceProvider services, Sessions sessions) {
        if (ReferenceEquals(services, sessions.RootServices)) {
            throw new InvalidOperationException(
                "Session was resolved from the root provider, so it stays open until the app stops. "
                + "Resolve it in a scope (IServiceScopeFactory.CreateScope), "
                + "and dispose that scope at the end of the view.");
        }
        Services = services;
        this.sessions = sessions;
    }

    public bool IsOpen => sessions.IsOpen(this);

    internal IServiceProvider Services { get; }

    internal bool IsBusy {
        get {
            lock (gate) {
                return queued > 0;
            }
        }
    }

    public void Open(Func<Func<Task>, Task>? dispatcher = null) {
        if (dispatcher is not null) {
            dispatch = dispatcher;
        }
        sessions.Add(this);
    }

    public void Close() => sessions.Remove(this);

    public void Dispose() => Close();

    internal void Track(Presenter presenter) {
        lock (gate) {
            presenters.Add(presenter);
        }
    }

    internal Presenter? Find(Type presenter) {
        lock (gate) {
            return presenters.Find(p => p.GetType() == presenter);
        }
    }

    internal Task EnqueueAsync(Func<Task> delivery) {
        lock (gate) {
            queued++;
            var next = queue.ContinueWith(_ => dispatch(delivery), TaskScheduler.Default).Unwrap();
            queue = next.ContinueWith(_ => Dequeued(), TaskScheduler.Default);
            return next;
        }
    }

    void Dequeued() {
        lock (gate) {
            queued--;
        }
    }
}
