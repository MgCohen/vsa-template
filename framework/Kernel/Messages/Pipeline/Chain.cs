namespace Umpire.Messages.Handlers;

sealed class Chain {
    Chain(IReadOnlyList<Pipeline> order, IReadOnlyList<int[]> before) {
        Order = order;
        Before = before;
    }

    internal IReadOnlyList<Pipeline> Order { get; }

    internal IReadOnlyList<int[]> Before { get; }

    internal bool HasSingle => Order.Any(p => p.Single);

    internal static Chain Of(Type message, IReadOnlyList<Pipeline> pipelines, Pipeline fallback) {
        var on = pipelines.Where(p => MessageTypes.Reaches(message, p.Message)).ToList();
        List<Pipeline> order = [.. on
            .OrderByDescending(p => on.Count(o => MessageTypes.IsNarrower(p.Message, o.Message)))
            .ThenBy(p => p.Message.FullName, StringComparer.Ordinal), fallback];
        var before = order.Select(p => p == fallback ? Roots(order, fallback)
            : EarlierOfSameType(order, p) is { } earlier ? [earlier] : Below(order, p, fallback)).ToList();
        return new Chain(order, before);
    }

    static int? EarlierOfSameType(List<Pipeline> order, Pipeline pipeline) {
        var place = order.IndexOf(pipeline);
        var index = place == 0 ? -1 : order.FindLastIndex(place - 1, p => p.Message == pipeline.Message);
        return index < 0 ? null : index;
    }

    static int[] Below(List<Pipeline> order, Pipeline above, Pipeline fallback) =>
        [.. order
            .Select((p, index) => new IndexedPipeline(p, index))
            .Where(e => e.Pipeline != fallback && MessageTypes.IsNarrower(e.Pipeline.Message, above.Message)
                && !order.Exists(r => r != fallback
                    && MessageTypes.IsNarrower(e.Pipeline.Message, r.Message) && MessageTypes.IsNarrower(r.Message, above.Message)))
            .Select(e => e.Index)];

    static int[] Roots(List<Pipeline> order, Pipeline fallback) =>
        [.. order
            .Select((p, index) => new IndexedPipeline(p, index))
            .Where(e => e.Pipeline != fallback
                && !order.Exists(o => o != fallback && MessageTypes.IsNarrower(e.Pipeline.Message, o.Message)))
            .Select(e => e.Index)];
}
