namespace Umpire.Messages.Handlers;

sealed class Routed(Dictionary<Pipeline, List<RouteHandler>> handlers, IReadOnlyList<string> closeFailures) {
    RoutedHandlers? final;

    internal IReadOnlyList<string> CloseFailures => closeFailures;

    internal bool HasTie => handlers.Any(e => e.Key.Single && HandlerSource.HasTie(e.Value));

    internal RoutedHandlers Final(Type message) => final ??= RoutedHandlers.Of(handlers, message, closeFailures);

    internal RoutedHandlers With(IReadOnlyList<Subscription> scoped, HandlerRoutes routes, Type message) {
        if (scoped.Count == 0) {
            return Final(message);
        }
        var merged = handlers.ToDictionary(e => e.Key, e => new List<RouteHandler>(e.Value));
        foreach (var added in routes.Distribute(routes.FromInstances(scoped, message))) {
            if (!merged.TryGetValue(added.Key, out var list)) {
                merged[added.Key] = list = [];
            }
            list.AddRange(added.Value.Where(h => !list.Exists(o => Equals(o.Key, h.Key))));
        }
        return RoutedHandlers.Of(merged, message, closeFailures);
    }
}

sealed class RoutedHandlers {
    readonly Dictionary<Pipeline, IReadOnlyList<RouteHandler>> byPipeline;

    RoutedHandlers(Dictionary<Pipeline, IReadOnlyList<RouteHandler>> byPipeline, IReadOnlyList<string> closeFailures) {
        this.byPipeline = byPipeline;
        CloseFailures = closeFailures;
        All = [.. byPipeline.Values.SelectMany(h => h)];
    }

    internal IReadOnlyList<string> CloseFailures { get; }

    internal IReadOnlyList<RouteHandler> All { get; }

    internal IReadOnlyList<RouteHandler> Of(Pipeline pipeline) =>
        byPipeline.TryGetValue(pipeline, out var handlers) ? handlers : [];

    internal static RoutedHandlers Of(
        Dictionary<Pipeline, List<RouteHandler>> handlers, Type message, IReadOnlyList<string> closeFailures) =>
        new(handlers.ToDictionary(
                e => e.Key,
                e => e.Key.Single ? HandlerSource.Nearest(e.Value, message) : (IReadOnlyList<RouteHandler>)e.Value),
            closeFailures);
}
