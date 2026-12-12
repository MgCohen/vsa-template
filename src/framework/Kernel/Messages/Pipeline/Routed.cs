namespace Umpire.Messages.Handlers;

sealed class Routed(Dictionary<Pipeline, List<RouteHandler>> handlers, IReadOnlyList<string> closeFailures) {
    RoutedHandlers? final;

    internal IReadOnlyList<string> CloseFailures => closeFailures;

    internal bool HasTie => handlers.Any(e => e.Key.Single && HandlerSource.HasTie(e.Value));

    internal RoutedHandlers Final(Type message) => final ??= RoutedHandlers.Of(handlers, message, closeFailures);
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
                e => e.Key.Single ? HandlerSource.Nearest(MessageTypes.ForOneHandler(e.Value, message), message) : (IReadOnlyList<RouteHandler>)e.Value),
            closeFailures);
}
