namespace Umpire.Messages.Handlers;

using System.Collections.Concurrent;

sealed class PipelineSet {
    readonly IReadOnlyList<Pipeline> pipelines;
    readonly ConcurrentDictionary<Type, Chain> chains = new();
    readonly ConcurrentDictionary<HandlerKey, IReadOnlyList<Pipeline>> owners = new();

    internal PipelineSet(
        IServiceProvider root, IEnumerable<PipelineDefinition> definitions,
        IEnumerable<AfterHandledCall> afterHandled, IEnumerable<AddedStep> addedSteps) {
        List<AddedStep> added = [.. addedSteps];
        List<PipelineDefinition> all = [.. PipelineDefinition.SharedStagesOnFirst(definitions, added)];
        List<AfterHandledCall> after = [.. afterHandled];
        pipelines = [.. all.Select(d => new Pipeline(d, root, after))];
        Fallback = new Pipeline(
            PipelineDefinition.Default([.. all.SelectMany(d => d.Calls).Distinct()]).With(added), root, after);
        Listed = [.. all.SelectMany(d => d.Handlers)];
    }

    internal Pipeline Fallback { get; }

    internal IReadOnlyList<Type> Listed { get; }

    internal Chain ChainOf(Type message) => chains.GetOrAdd(message, m => Chain.Of(m, pipelines, Fallback));

    internal Dictionary<Pipeline, List<RouteHandler>> Distribute(IEnumerable<RouteHandler> handlers) {
        var byPipeline = new Dictionary<Pipeline, List<RouteHandler>>();
        foreach (var handler in handlers) {
            foreach (var pipeline in OwnersOf(handler)) {
                if (!byPipeline.TryGetValue(pipeline, out var list)) {
                    byPipeline[pipeline] = list = [];
                }
                if (!list.Exists(h => Equals(h.Key, handler.Key))) {
                    list.Add(handler);
                }
            }
        }
        return byPipeline;
    }

    internal IReadOnlyList<Pipeline> OwnersOf(RouteHandler handler) =>
        owners.GetOrAdd(new HandlerKey(handler.Handler, handler.Message), key => {
            var candidates = pipelines
                .Where(p => MessageTypes.Reaches(key.Message, p.Message) && p.Definition.Takes(key.Handler))
                .ToList();
            List<Pipeline> nearest =
                [.. candidates.Where(p => !candidates.Exists(o => MessageTypes.IsNarrower(o.Message, p.Message)))];
            return nearest.Count > 0 ? nearest : [Fallback];
        });
}
