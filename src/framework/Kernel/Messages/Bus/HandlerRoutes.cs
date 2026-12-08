namespace Umpire.Messages.Handlers;

using System.Collections.Concurrent;

sealed class HandlerRoutes {
    readonly PipelineSet set;
    readonly IReadOnlyList<Type> scanned;
    readonly ConcurrentDictionary<Type, HandlerSource> sourceOf = new();
    readonly object gate = new();
    List<Subscription> appWide = [];
    HandlerSource appTypes;
    ConcurrentDictionary<Type, Routed> routed = new();

    internal HandlerRoutes(PipelineSet set, IReadOnlyList<Type> scanned) {
        this.set = set;
        this.scanned = scanned;
        appTypes = new HandlerSource(scanned);
    }

    internal HandlerSource AppTypes => Volatile.Read(ref appTypes);

    internal IDisposable Subscribe(Subscription subscription) {
        lock (gate) {
            Volatile.Write(ref appWide, [.. appWide, subscription]);
            Changed();
        }
        return new Unsubscribe(() => {
            lock (gate) {
                Volatile.Write(ref appWide, [.. appWide.Where(s => s != subscription)]);
                Changed();
            }
        });
    }

    internal Routed Of(Type message) {
        var current = Volatile.Read(ref routed);
        return current.GetOrAdd(message, m => {
            var source = Volatile.Read(ref appTypes);
            var instances = Volatile.Read(ref appWide).Where(s => s.Instance is not null).ToList();
            return new Routed(
                set.Distribute(source.For(m).Concat(FromInstances(instances, m))),
                source.CloseFailures(m));
        });
    }

    internal RoutedHandlers With(Type message, IReadOnlyList<Subscription> scoped) =>
        Of(message).With(scoped, this, message);

    internal Dictionary<Pipeline, List<RouteHandler>> Distribute(IEnumerable<RouteHandler> handlers) =>
        set.Distribute(handlers);

    internal IEnumerable<RouteHandler> FromInstances(IEnumerable<Subscription> subscriptions, Type message) =>
        subscriptions.SelectMany(s => SourceOf(s.Handler).For(message)
            .Select(r => s.Instance is null ? r : r with { Instance = s.Instance }));

    void Changed() {
        Volatile.Write(ref appTypes,
            new HandlerSource(scanned.Concat(appWide.Where(s => s.Instance is null).Select(s => s.Handler))));
        Volatile.Write(ref routed, new ConcurrentDictionary<Type, Routed>());
    }

    HandlerSource SourceOf(Type handler) => sourceOf.GetOrAdd(handler, h => new HandlerSource([h]));
}
