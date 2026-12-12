namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

static class HandlerPlacement {
    internal static Pipeline OwnerOf(Type handler, Type message, IReadOnlyList<Pipeline> pipelines, Pipeline fallback) {
        List<Pipeline> candidates = [.. pipelines
            .Where(p => MessageTypes.Reaches(message, p.Message) && p.Definition.Takes(handler))];
        List<Pipeline> left = [.. candidates.Where(p => !candidates.Exists(o => MessageTypes.IsNarrower(o.Message, p.Message)))];
        left = Prefer(left, p => !p.Message.IsInterface);
        left = Prefer(left, p => p.Definition.Accepts(typeof(IHandler), handler) == Acceptance.Match);
        return left.Count switch {
            0 => fallback,
            1 => left[0],
            _ => throw Tie(handler, message, left),
        };
    }

    static List<Pipeline> Prefer(List<Pipeline> left, Func<Pipeline, bool> better) {
        if (left.Count < 2) {
            return left;
        }
        List<Pipeline> preferred = [.. left.Where(better)];
        return preferred.Count > 0 ? preferred : left;
    }

    static InvalidOperationException Tie(Type handler, Type message, List<Pipeline> left) =>
        new($"{handler.FullName} matches the pipelines of {left[0].Message.Name} and {left[1].Message.Name}, "
            + $"so it has no one pipeline for {message.Name}. Add new PipelineBuilder<{message.Name}>(), "
            + "or make one of the pipelines refuse it with Where or Filter.");
}
