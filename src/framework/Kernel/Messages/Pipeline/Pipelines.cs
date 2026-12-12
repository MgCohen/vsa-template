namespace Umpire.Messages.Handlers;

using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Umpire.Kernels;
using Umpire.Messages.Contracts;

public sealed class Pipelines {
    internal const string NoValueCode = "message.no_value";

    static readonly MethodInfo untyped = typeof(Pipelines).GetMethod(nameof(UntypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    readonly IServiceProvider root;
    readonly HubSteps hubSteps;
    readonly IReadOnlyList<Pipeline> pipelines;
    readonly Pipeline fallback;
    readonly IReadOnlyList<Type> scanned;
    readonly ConcurrentDictionary<Type, Chain> chains = new();
    readonly ConcurrentDictionary<HandlerKey, IReadOnlyList<Pipeline>> owners = new();
    readonly ConcurrentDictionary<Type, HandlerSource> sourceOf = new();
    readonly ConcurrentDictionary<Type, Func<object, Bus, CancellationToken, Task<IMessageResult>>> untypedRuns = new();
    readonly object gate = new();
    List<Subscription> appWide = [];
    HandlerSource appTypes;
    ConcurrentDictionary<Type, Routed> routed = new();

    internal Pipelines(
        IServiceProvider root, IEnumerable<PipelineDefinition> definitions, IEnumerable<HubStepEntry> hubSteps,
        IEnumerable<AfterHandledCall> afterHandled, IEnumerable<AddedStep> addedSteps) {
        this.root = root;
        this.hubSteps = new HubSteps(hubSteps);
        List<AddedStep> added = [.. addedSteps];
        List<PipelineDefinition> all = [.. PipelineDefinition.SharedStagesOnFirst(definitions, added)];
        List<AfterHandledCall> after = [.. afterHandled];
        pipelines = [.. all.Select(d => new Pipeline(d, root, after))];
        fallback = new Pipeline(
            PipelineDefinition.Default().With(added), root, after);
        var types = root.GetService<AppTypes>();
        List<Type> listed = [.. all.SelectMany(d => d.Handlers)];
        listed.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        scanned = [.. (types is null ? [] : MessageScan.Handlers(types)).Concat(listed).Distinct()];
        appTypes = new HandlerSource(scanned);
        Router = new ScopeRouter(
            root.GetService<ILoggerFactory>()?.CreateLogger("Umpire.Messages.ScopeRouter") ?? NullLogger.Instance);
    }

    internal ScopeRouter Router { get; }

    internal bool IsRoot(IServiceProvider services) => ReferenceEquals(services, root);

    internal Task<Result<TResponse>> PublishAsync<TResponse>(IMessage<TResponse> message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return hubSteps.RunAsync(message, bus.Services, ct,
            async () => Combine<TResponse>(await RunChainAsync(message, bus, ct)),
            error => (Result<TResponse>)error);
    }

    internal Task<Result> PublishAsync(IMessage message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return hubSteps.RunAsync(message, bus.Services, ct,
            async () => CombineReactions(await RunChainAsync(message, bus, ct)),
            error => (Result)error);
    }

    internal Task<IMessageResult> PublishObjectAsync(object message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return untypedRuns.GetOrAdd(message.GetType(), UntypedRun)(message, bus, ct);
    }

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

    internal void CheckStart(MessageChecks checks, Action<MessageCheckLevel, string> report) {
        var errors = new List<string>();
        var types = root.GetRequiredService<AppTypes>();
        foreach (var handler in appTypes.Closed.Where(h => MessageScan.InModule(types, h))) {
            foreach (var message in MessageTypes.OfHandler(handler)) {
                if (MessageTypes.ResponseOf(message) is { } response && response != typeof(Unit)
                    && !ChainOf(message).HasSingle) {
                    errors.Add(
                        $"{handler.FullName} handles {message.Name}, which returns {response.Name}, and no pipeline "
                        + $"with one handler runs {message.Name}, so a publish cannot get its value. "
                        + "Add a pipeline with SingleHandler() for its message kind.");
                }
            }
        }
        foreach (var handler in appTypes.Closed.Where(h => MessageScan.InModule(types, h))) {
            foreach (var message in MessageTypes.OfHandler(handler)) {
                var shared = OwnersOf(new RouteHandler(message, handler))
                    .GroupBy(p => p.Message)
                    .FirstOrDefault(g => g.Count() > 1);
                if (shared is not null) {
                    errors.Add(
                        $"{handler.FullName} is a handler of two pipelines of {shared.Key.Name}, so it runs two times "
                        + $"for each {message.Name}. Exclude it from one pipeline with Except.");
                }
            }
        }
        var exact = appTypes.Closed
            .Where(h => MessageScan.InModule(types, h))
            .SelectMany(h => MessageTypes.OfHandler(h).Select(m => new RouteHandler(m, h)))
            .SelectMany(r => OwnersOf(r).Where(p => p.Single).Select(p => new OwnedHandler(p, r)))
            .GroupBy(e => new PipelineMessage(e.Pipeline, e.Handler.Message))
            .Where(g => g.Select(e => e.Handler.Handler).Distinct().Count() > 1);
        foreach (var two in exact) {
            var names = two.Select(e => e.Handler.Handler.FullName).Distinct().ToList();
            errors.Add(
                $"{two.Key.Message.FullName} has two handlers: {names[0]} and {names[1]}. "
                + $"The pipeline of {two.Key.Pipeline.Message.Name} runs one handler. Remove one of them.");
        }
        if (errors.Count > 0) {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
        foreach (var message in MessageScan.Messages(types)) {
            var route = RoutedOf(message);
            if (route.HasTie) {
                continue;
            }
            var final = route.Final(message);
            foreach (var single in ChainOf(message).Order.Where(p => p.Single && final.Of(p).Count == 0)) {
                report(checks.NoHandler,
                    $"{message.FullName} has no handler in the pipeline of {single.Message.Name}, "
                    + $"so each publish of it gives the error {PipelineRun.NoHandlerCode}. Add one handler for it.");
            }
            if (final.All.Count > 0 && final.All.All(h => final.Of(fallback).Contains(h))) {
                report(checks.OnlyDefault,
                    $"{message.FullName} has handlers only in the default pipeline: "
                    + string.Join(", ", final.All.Select(h => h.Handler.Name).Distinct())
                    + ". Its kind has no pipeline of its own.");
            }
        }
    }

    async Task<IMessageResult> UntypedAsync<TResponse>(object message, Bus bus, CancellationToken ct) =>
        await PublishAsync((IMessage<TResponse>)message, bus, ct);

    async Task<IMessageResult> UntypedReactionsAsync(object message, Bus bus, CancellationToken ct) =>
        await PublishAsync((IMessage)message, bus, ct);

    Func<object, Bus, CancellationToken, Task<IMessageResult>> UntypedRun(Type message) {
        var response = MessageTypes.ResponseOf(message);
        if (response is null) {
            return message is { IsClass: true } && typeof(IMessage).IsAssignableFrom(message)
                ? UntypedReactionsAsync
                : throw new InvalidOperationException(
                    $"{message.FullName} is not a message, so the bus cannot publish it. A message implements IMessage.");
        }
        return (Func<object, Bus, CancellationToken, Task<IMessageResult>>)untyped.MakeGenericMethod(response)
            .CreateDelegate(typeof(Func<object, Bus, CancellationToken, Task<IMessageResult>>), this);
    }

    async Task<ChainRun> RunChainAsync(object message, Bus bus, CancellationToken ct) {
        var type = message.GetType();
        var chain = ChainOf(type);
        var handlers = RoutedOf(type).With(bus.Subscriptions, this, type);
        var ran = new HashSet<object>();
        var envelopes = new Envelope?[chain.Order.Count];
        var continued = new bool[chain.Order.Count];
        var handled = chain.Order.Any(p => p.Single && handlers.Of(p).Count > 0);
        for (var i = 0; i < chain.Order.Count; i++) {
            if (chain.Before[i].Length > 0 && !chain.Before[i].Any(b => continued[b])) {
                continue;
            }
            var pipeline = chain.Order[i];
            var own = handlers.Of(pipeline);
            if (pipeline == fallback && own.Count == 0) {
                continue;
            }
            if (pipeline.Single && own.Count == 0 && handled) {
                continued[i] = true;
                continue;
            }
            var envelope = await pipeline.RunAsync(message, bus.Services, ct, own, ran, handlers.CloseFailures);
            if (pipeline.Definition.AcrossScopes) {
                var across = pipeline;
                Router.Route(new ScopeRun(across, message,
                    target => RoutedOf(type).With(target.Subscriptions, this, type).Of(across), handlers.CloseFailures), bus);
            }
            envelopes[i] = envelope;
            continued[i] = envelope.State == EnvelopeState.Accepted && !envelope.EndedRun && !pipeline.Definition.EndsRun;
        }
        return new ChainRun(chain, envelopes, type);
    }

    static Result CombineReactions(ChainRun run) {
        var ran = run.Envelopes.OfType<Envelope>().ToList();
        if (ran.Find(e => e.Error is not null) is { } failed) {
            return ((Result)failed.Error!).On(failed);
        }
        return ran.Count > 0 ? Result.Success.On(ran[0]) : Result.Success;
    }

    static Result<TResponse> Combine<TResponse>(ChainRun run) {
        var chain = run.Chain;
        var envelopes = run.Envelopes;
        var message = run.Message;
        var ran = envelopes.OfType<Envelope>().ToList();
        if (ran.Find(e => e.Error is not null) is { } failed) {
            return ((Result<TResponse>)failed.Error!).On(failed);
        }
        for (var i = 0; i < envelopes.Length; i++) {
            if (chain.Order[i].Single && envelopes[i] is { } single) {
                return single.EndedRun && single.Result is not Result<TResponse>
                    ? new Error(NoValueCode,
                        $"{message.FullName} returns {typeof(TResponse).Name}, and a step ended its run with EndRun(), "
                        + "so the publish has no value. To stop a message with a value, use Reject(error).")
                    : EnvelopeResults.Of<TResponse>(single);
            }
        }
        if (Unit.Value is TResponse unit) {
            Result<TResponse> done = unit;
            return ran.Count > 0 ? done.On(ran[0]) : done;
        }
        return new Error(NoValueCode,
            $"{message.FullName} returns {typeof(TResponse).Name}, and no pipeline with one handler ran it, "
            + "so the publish has no value. Add a pipeline with SingleHandler() for its message kind, and a handler.");
    }

    void Changed() {
        Volatile.Write(ref appTypes, new HandlerSource(scanned.Concat(appWide.Where(s => s.Instance is null).Select(s => s.Handler))));
        Volatile.Write(ref routed, new ConcurrentDictionary<Type, Routed>());
    }

    Chain ChainOf(Type message) => chains.GetOrAdd(message, m => Chain.Of(m, pipelines, fallback));

    Routed RoutedOf(Type message) {
        var current = Volatile.Read(ref routed);
        return current.GetOrAdd(message, m => {
            var source = Volatile.Read(ref appTypes);
            var instances = Volatile.Read(ref appWide).Where(s => s.Instance is not null).ToList();
            return new Routed(
                Distribute(source.For(m).Concat(FromInstances(instances, m))),
                source.CloseFailures(m));
        });
    }

    internal IEnumerable<RouteHandler> FromInstances(IEnumerable<Subscription> subscriptions, Type message) =>
        subscriptions.SelectMany(s => SourceOf(s.Handler).For(message)
            .Select(r => s.Instance is null ? r : r with { Instance = s.Instance }));

    HandlerSource SourceOf(Type handler) => sourceOf.GetOrAdd(handler, h => new HandlerSource([h]));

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

    IReadOnlyList<Pipeline> OwnersOf(RouteHandler handler) => owners.GetOrAdd(new HandlerKey(handler.Handler, handler.Message), key => {
        var candidates = pipelines
            .Where(p => MessageTypes.Reaches(key.Message, p.Message) && p.Definition.Takes(key.Handler))
            .ToList();
        List<Pipeline> nearest = [.. candidates.Where(p => !candidates.Exists(o => MessageTypes.IsNarrower(o.Message, p.Message)))];
        return nearest.Count > 0 ? nearest : [fallback];
    });
}
