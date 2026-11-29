namespace Umpire.Vsa.Presenters;

public sealed class Sessions(IServiceProvider rootServices) {
    readonly object gate = new();
    readonly HashSet<Session> open = [];
    readonly HashSet<Task> pending = [];

    public int Count {
        get {
            lock (gate) {
                return open.Count;
            }
        }
    }

    internal IServiceProvider RootServices => rootServices;

    public async Task IdleAsync() {
        while (true) {
            Task[] now;
            lock (gate) {
                now = [.. pending];
            }
            if (now.Length == 0) {
                return;
            }
            await Task.WhenAll(now).ConfigureAwait(false);
        }
    }

    internal IReadOnlyList<Session> Now() {
        lock (gate) {
            return [.. open];
        }
    }

    internal void Add(Session session) {
        lock (gate) {
            open.Add(session);
        }
    }

    internal void Remove(Session session) {
        lock (gate) {
            open.Remove(session);
        }
    }

    internal bool IsOpen(Session session) {
        lock (gate) {
            return open.Contains(session);
        }
    }

    internal void Track(Task delivery) {
        lock (gate) {
            pending.Add(delivery);
        }
        delivery.ContinueWith(Untrack, CancellationToken.None, TaskContinuationOptions.None, TaskScheduler.Default);
    }

    void Untrack(Task done) {
        _ = done.Exception;
        lock (gate) {
            pending.Remove(done);
        }
    }
}
