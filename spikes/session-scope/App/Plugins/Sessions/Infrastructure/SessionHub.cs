namespace SessionNotes.Plugins.Sessions.Infrastructure;

using Microsoft.Extensions.Logging;
using Umpire.Messages.Contracts;
using Umpire.Vsa.Contracts.Events;

public sealed partial class SessionHub(IServiceProvider root, ILogger<SessionHub> logger) {
    readonly object gate = new();
    readonly Dictionary<Session, HashSet<Type>> subscriptions = [];
    readonly HashSet<Task> pending = [];

    internal IServiceProvider Root => root;

    public int Subscribers {
        get {
            lock (gate) {
                return subscriptions.Count;
            }
        }
    }

    internal void Subscribe(Session session, Type eventType) {
        lock (gate) {
            if (session.IsClosed) {
                return;
            }
            if (!subscriptions.TryGetValue(session, out var types)) {
                subscriptions[session] = types = [];
            }
            types.Add(eventType);
        }
    }

    internal void Remove(Session session) {
        lock (gate) {
            subscriptions.Remove(session);
        }
    }

    internal void Out(IntegrationEvent integrationEvent, Session from) {
        foreach (var session in SubscribersOf(integrationEvent.GetType(), from)) {
            Track(DeliverAsync(session, integrationEvent));
        }
    }

    internal Task InAsync(Session session, IntegrationEvent integrationEvent) =>
        session.RunAsync(() => DeliverInScopeAsync(session, integrationEvent));

    async Task DeliverInScopeAsync(Session session, IntegrationEvent integrationEvent) {
        if (session.IsClosed) {
            return;
        }
        var result = await SessionPipeline.Builder().Build(session.Services).SendAsync<Unit>(integrationEvent);
        if (result.Error is { } error) {
            LogFailed(session.Id, integrationEvent.GetType().Name, error.Message);
        }
        session.RaiseDelivered();
    }

    public async Task IdleAsync() {
        while (true) {
            Task[] now;
            lock (gate) {
                now = [.. pending];
            }
            if (now.Length == 0) {
                return;
            }
            await Task.WhenAll(now);
        }
    }

    async Task DeliverAsync(Session session, IntegrationEvent integrationEvent) {
        try {
            await session.EnqueueAsync(() => DeliverInScopeAsync(session, integrationEvent));
        } catch (Exception e) when (!session.IsClosed) {
            LogThrew(e, session.Id, integrationEvent.GetType().Name);
        } catch (Exception) {
            return;
        }
    }

    void Track(Task delivery) {
        lock (gate) {
            pending.Add(delivery);
        }
        delivery.ContinueWith(done => {
            lock (gate) {
                pending.Remove(done);
            }
        }, TaskScheduler.Default);
    }

    List<Session> SubscribersOf(Type eventType, Session from) {
        lock (gate) {
            return [.. subscriptions
                .Where(s => s.Key != from && s.Value.Any(t => t.IsAssignableFrom(eventType)))
                .Select(s => s.Key)];
        }
    }

    [LoggerMessage(LogLevel.Error, "Session {Session} failed on {Event}: {Error}")]
    partial void LogFailed(Guid session, string @event, string error);

    [LoggerMessage(LogLevel.Error, "Session {Session} failed on {Event}.")]
    partial void LogThrew(Exception e, Guid session, string @event);
}
