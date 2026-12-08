namespace Umpire.Messages.Handlers;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

static class StartChecks {
    internal static void Run(
        PipelineSet set, HandlerRoutes routes, AppTypes types, MessageChecks checks,
        Action<MessageCheckLevel, string> report) {
        var errors = Errors(set, [.. routes.AppTypes.Closed.Where(h => MessageScan.InModule(types, h))]);
        if (errors.Count > 0) {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
        foreach (var message in MessageScan.Messages(types)) {
            Report(set, routes.Of(message), message, checks, report);
        }
    }

    static List<string> Errors(PipelineSet set, IReadOnlyList<Type> closed) {
        var errors = new List<string>();
        foreach (var handler in closed) {
            foreach (var message in MessageTypes.OfHandler(handler)) {
                if (MessageTypes.ResponseOf(message) is { } response && response != typeof(Unit)
                    && !set.ChainOf(message).HasSingle) {
                    errors.Add(
                        $"{handler.FullName} handles {message.Name}, which returns {response.Name}, and no pipeline "
                        + $"with one handler runs {message.Name}, so a publish cannot get its value. "
                        + "Add a pipeline with SingleHandler() for its message kind.");
                }
            }
        }
        foreach (var handler in closed) {
            foreach (var message in MessageTypes.OfHandler(handler)) {
                var shared = set.OwnersOf(new RouteHandler(message, handler))
                    .GroupBy(p => p.Message)
                    .FirstOrDefault(g => g.Count() > 1);
                if (shared is not null) {
                    errors.Add(
                        $"{handler.FullName} is a handler of two pipelines of {shared.Key.Name}, so it runs two times "
                        + $"for each {message.Name}. Exclude it from one pipeline with Except.");
                }
            }
        }
        var exact = closed
            .SelectMany(h => MessageTypes.OfHandler(h).Select(m => new RouteHandler(m, h)))
            .SelectMany(r => set.OwnersOf(r).Where(p => p.Single).Select(p => new OwnedHandler(p, r)))
            .GroupBy(e => new PipelineMessage(e.Pipeline, e.Handler.Message))
            .Where(g => g.Select(e => e.Handler.Handler).Distinct().Count() > 1);
        foreach (var two in exact) {
            var names = two.Select(e => e.Handler.Handler.FullName).Distinct().ToList();
            errors.Add(
                $"{two.Key.Message.FullName} has two handlers: {names[0]} and {names[1]}. "
                + $"The pipeline of {two.Key.Pipeline.Message.Name} runs one handler. Remove one of them.");
        }
        return errors;
    }

    static void Report(
        PipelineSet set, Routed route, Type message, MessageChecks checks, Action<MessageCheckLevel, string> report) {
        if (route.HasTie) {
            return;
        }
        var final = route.Final(message);
        foreach (var single in set.ChainOf(message).Order.Where(p => p.Single && final.Of(p).Count == 0)) {
            report(checks.NoHandler,
                $"{message.FullName} has no handler in the pipeline of {single.Message.Name}, "
                + $"so each publish of it gives the error {PipelineRun.NoHandlerCode}. Add one handler for it.");
        }
        if (final.All.Count > 0 && final.All.All(h => final.Of(set.Fallback).Contains(h))) {
            report(checks.OnlyDefault,
                $"{message.FullName} has handlers only in the default pipeline: "
                + string.Join(", ", final.All.Select(h => h.Handler.Name).Distinct())
                + ". Its kind has no pipeline of its own.");
        }
    }
}
