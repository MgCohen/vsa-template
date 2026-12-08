namespace Umpire.Messages.Handlers;

using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed class Pipelines {
    static readonly MethodInfo untyped =
        typeof(Pipelines).GetMethod(nameof(UntypedAsync), BindingFlags.NonPublic | BindingFlags.Instance)!;

    readonly IServiceProvider root;
    readonly HubSteps hubSteps;
    readonly PipelineSet set;
    readonly HandlerRoutes routes;
    readonly ConcurrentDictionary<Type, Func<object, Bus, CancellationToken, Task<IMessageResult>>> untypedRuns = new();

    internal Pipelines(
        IServiceProvider root, IEnumerable<PipelineDefinition> definitions, IEnumerable<HubStepEntry> hubSteps,
        IEnumerable<AfterHandledCall> afterHandled, IEnumerable<AddedStep> addedSteps) {
        this.root = root;
        this.hubSteps = new HubSteps(hubSteps);
        set = new PipelineSet(root, definitions, afterHandled, addedSteps);
        var types = root.GetService<AppTypes>();
        set.Listed.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        IReadOnlyList<Type> scanned =
            [.. (types is null ? [] : MessageScan.Handlers(types)).Concat(set.Listed).Distinct()];
        routes = new HandlerRoutes(set, scanned);
        Router = new ScopeRouter(
            root.GetService<ILoggerFactory>()?.CreateLogger("Umpire.Messages.ScopeRouter") ?? NullLogger.Instance);
    }

    internal ScopeRouter Router { get; }

    internal bool IsRoot(IServiceProvider services) => ReferenceEquals(services, root);

    internal Task<Result<TResponse>> PublishAsync<TResponse>(
        IMessage<TResponse> message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return hubSteps.RunAsync(message, bus.Services, ct,
            () => RunChainAsync<TResponse>(message, bus, ct),
            error => (Result<TResponse>)error);
    }

    internal Task<IMessageResult> PublishObjectAsync(object message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return untypedRuns.GetOrAdd(message.GetType(), UntypedRun)(message, bus, ct);
    }

    internal IDisposable Subscribe(Subscription subscription) => routes.Subscribe(subscription);

    internal void CheckStart(MessageChecks checks, Action<MessageCheckLevel, string> report) =>
        StartChecks.Run(set, routes, root.GetRequiredService<AppTypes>(), checks, report);

    async Task<IMessageResult> UntypedAsync<TResponse>(object message, Bus bus, CancellationToken ct) =>
        await PublishAsync((IMessage<TResponse>)message, bus, ct);

    Func<object, Bus, CancellationToken, Task<IMessageResult>> UntypedRun(Type message) {
        var response = MessageTypes.ResponseOf(message) ?? throw new InvalidOperationException(
            $"{message.FullName} is not a message, so the bus cannot publish it. "
            + "A message implements IMessage<TResponse>.");
        return (Func<object, Bus, CancellationToken, Task<IMessageResult>>)untyped.MakeGenericMethod(response)
            .CreateDelegate(typeof(Func<object, Bus, CancellationToken, Task<IMessageResult>>), this);
    }

    async Task<Result<TResponse>> RunChainAsync<TResponse>(object message, Bus bus, CancellationToken ct) {
        var type = message.GetType();
        var chain = set.ChainOf(type);
        var handlers = routes.With(type, bus.Subscriptions);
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
            if (pipeline == set.Fallback && own.Count == 0) {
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
                    target => routes.With(type, target.Subscriptions).Of(across), handlers.CloseFailures), bus);
            }
            envelopes[i] = envelope;
            continued[i] = envelope.State == EnvelopeState.Accepted && !envelope.EndedRun
                && !pipeline.Definition.EndsRun;
        }
        return ChainResults.Combine<TResponse>(chain, envelopes, type);
    }
}
