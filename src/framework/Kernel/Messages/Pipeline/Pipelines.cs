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
    readonly ConcurrentDictionary<Type, PublishPlan> plans = new();
    readonly ConcurrentDictionary<Type, Func<object, Envelope?, IServiceProvider, CancellationToken, Envelope>> creators = new();
    readonly ConcurrentDictionary<HandlerKey, IReadOnlyList<Pipeline>> owners = new();
    readonly ConcurrentDictionary<Type, Func<object, Bus, CancellationToken, Task<IMessageResult>>> untypedRuns = new();
    readonly HandlerSource appTypes;
    readonly BusSettings settings;
    readonly ConcurrentDictionary<Type, ScopeLists> eachPublish = new();

    internal Pipelines(
        IServiceProvider root, IEnumerable<PipelineDefinition> definitions, IEnumerable<HubStepEntry> hubSteps,
        IEnumerable<AfterHandledCall> afterHandled, IEnumerable<AddedStep> addedSteps, BusSettings settings) {
        this.root = root;
        this.hubSteps = new HubSteps(hubSteps);
        this.settings = settings;
        List<AddedStep> added = [.. addedSteps];
        List<PipelineDefinition> all = [.. definitions.Select(d => WithBusDefaults(d, added))];
        List<AfterHandledCall> after = [.. afterHandled];
        pipelines = [.. all.Select(d => new Pipeline(d, root, after))];
        fallback = new Pipeline(WithBusDefaults(settings.Fallback(), added), root, after);
        var types = root.GetService<AppTypes>();
        List<Type> listed = [.. all.SelectMany(d => d.Handlers)];
        listed.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        appTypes = new HandlerSource([.. (types is null ? [] : MessageScan.Handlers(types)).Concat(listed).Distinct()]);
        Router = new ScopeRouter(
            root.GetService<ILoggerFactory>()?.CreateLogger("Umpire.Messages.ScopeRouter") ?? NullLogger.Instance);
    }

    internal ScopeRouter Router { get; }

    PipelineDefinition WithBusDefaults(PipelineDefinition definition, List<AddedStep> added) =>
        definition.With(added) with { ThrowStop = definition.ThrowStop ?? settings.ThrowStop };

    internal Task<Result<TResponse>> PublishAsync<TResponse>(IMessage<TResponse> message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return hubSteps.RunAsync(message, bus.Services, ct,
            async () => Typed<TResponse>(await RunPublishAsync(message, bus, ct)),
            error => (Result<TResponse>)error);
    }

    internal Task<Result> PublishAsync(IMessage message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        if (EnvelopeResults.HasResponse(message.GetType())) {
            return WithNoValueAsync(PublishObjectAsync(message, bus, ct));
        }
        return hubSteps.RunAsync(message, bus.Services, ct,
            async () => Untyped(await RunPublishAsync(message, bus, ct)),
            error => (Result)error);
    }

    static async Task<Result> WithNoValueAsync(Task<IMessageResult> typed) {
        var result = await typed;
        var plain = result.Error is { } error ? (Result)error : Result.Success;
        return result is IEnvelopeResult { Envelope: { } envelope } ? plain.On(envelope) : plain;
    }

    internal Task<IMessageResult> PublishObjectAsync(object message, Bus bus, CancellationToken ct) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        return untypedRuns.GetOrAdd(message.GetType(), UntypedRun)(message, bus, ct);
    }

    internal void CheckStart(MessageChecks checks, Action<MessageCheckLevel, string> report) {
        var types = root.GetRequiredService<AppTypes>();
        var known = MessageScan.Messages(types).ToList();
        ThrowIfAny(ShapeErrors(types, known));
        ThrowIfAny(PlanErrors(known, checks, report));
    }

    static void ThrowIfAny(List<string> errors) {
        if (errors.Count > 0) {
            throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
        }
    }

    List<string> ShapeErrors(AppTypes types, List<Type> known) {
        var errors = new List<string>();
        foreach (var handler in appTypes.Closed.Where(h => MessageScan.InModule(types, h))) {
            foreach (var message in MessageTypes.OfHandler(handler)) {
                try {
                    var owner = OwnersOf(new RouteHandler(message, handler))[0];
                    if (settings.WithoutDefaultPipeline && owner == fallback) {
                        errors.Add(OrphanBehaviours.HandlerText(handler, message));
                    }
                } catch (InvalidOperationException tie) {
                    errors.Add(tie.Message);
                }
            }
        }
        if (settings.WithoutDefaultPipeline) {
            errors.AddRange(new OrphanBehaviours(types, pipelines, known).Hooks());
        }
        foreach (var message in known) {
            try {
                MessageTypes.ResponseOf(message);
            } catch (InvalidOperationException twoResponses) {
                errors.Add(twoResponses.Message);
            }
        }
        return errors;
    }

    List<string> PlanErrors(List<Type> known, MessageChecks checks, Action<MessageCheckLevel, string> report) {
        var errors = new List<string>();
        foreach (var message in known) {
            var plan = PlanOf(message);
            if (plan.Tie is { } tie) {
                errors.Add(tie);
                continue;
            }
            if (plan.NoHandler is { } text) {
                report(checks.NoHandler, $"{text} Each publish of it gives the error {PipelineRun.NoHandlerCode}.");
                continue;
            }
            if (plan.Runs.All(r => r.Pipeline == fallback)) {
                report(checks.OnlyDefault,
                    $"{message.FullName} has handlers only in the default pipeline: "
                    + string.Join(", ", plan.Runs.SelectMany(r => r.Handlers).Select(h => h.Handler.Name).Distinct())
                    + ". Its kind has no pipeline of its own.");
            }
        }
        return errors;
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

    async Task<PublishRun> RunPublishAsync(object message, Bus bus, CancellationToken ct) {
        var type = message.GetType();
        var plan = PlanOf(type);
        if (plan.Tie is { } tie) {
            throw new InvalidOperationException(tie);
        }
        var envelope = creators.GetOrAdd(type, t => new MessageRoute(t).Create)(message, CurrentEnvelope.Value, bus.Services, ct);
        var run = new PublishRun(envelope);
        if (plan.NoHandler is { } text) {
            envelope.Accept(EnvelopeResults.Failed(type, new Error(PipelineRun.NoHandlerCode, text)));
            run.Fail(envelope.Error!);
            return run;
        }
        CurrentEnvelope.Value = envelope;
        var fault = new FirstFault(envelope);
        IReadOnlyList<IAfterCall> afterHooks = [];
        try {
            var each = RunBehaviours.Of(EachPublishOf(plan.Runs, envelope), envelope, made => afterHooks = made);
            envelope.Stage = EnvelopeStage.Validate;
            if (PipelineRun.Passes(each.Validators, envelope)) {
                envelope.Stage = EnvelopeStage.BeforeHooks;
                if (await PipelineRun.BeforeAsync(each.BeforeHooks, envelope)) {
                    await RunEachAsync(plan.Runs, run, bus);
                }
            }
        } catch (Exception e) {
            fault.Add(e);
        }
        envelope.EndLocalRuns();
        if (envelope.Error is { } stopped) {
            run.Fail(stopped);
        }
        if (afterHooks.Count > 0) {
            Settle(run);
            envelope.Stage = EnvelopeStage.AfterHooks;
            await PipelineRun.EachAfterAsync(afterHooks, envelope, fault);
        }
        fault.ThrowIfAny();
        return run;
    }

    async Task RunEachAsync(IReadOnlyList<LocalRun> runs, PublishRun run, Bus bus) {
        var envelope = run.Envelope;
        foreach (var local in runs) {
            await local.Pipeline.RunAsync(envelope, local.Handlers, local.Responder, false, local == runs[0]);
            if (local.Pipeline.Definition.AcrossScopes) {
                var message = local.Pipeline.Definition.FromOriginal ? envelope.OriginalMessage : envelope.Message;
                Router.Route(new ScopeRun(local.Pipeline, message, local.Handlers, local.Responder), bus);
            }
            if (local.Responder is not null) {
                run.Responded(EnvelopeResults.OutcomeOf(envelope), envelope.EndedRun, envelope.OutcomeOfResponder);
            }
            if (envelope.Error is { } error) {
                run.Fail(error);
            }
            if (envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted || envelope.EndedRun) {
                return;
            }
        }
    }

    ScopeLists EachPublishOf(IReadOnlyList<LocalRun> runs, Envelope envelope) {
        var type = envelope.Message.GetType();
        if (eachPublish.TryGetValue(type, out var found)) {
            return found;
        }
        List<ScopedRoute> routes = [.. runs.Select(local => local.Pipeline.ScopedOf(envelope))];
        var made = routes.Aggregate(ScopeLists.None, (each, route) => each.And(route.At(TriggerScope.EachPublish)));
        return routes.TrueForAll(route => route.Complete) ? eachPublish.GetOrAdd(type, made) : made;
    }

    static void Settle(PublishRun run) {
        var envelope = run.Envelope;
        if (envelope.State is EnvelopeState.Rejected or EnvelopeState.Faulted) {
            return;
        }
        var type = envelope.Message.GetType();
        if (run.Response is { } response && run.OfResponder) {
            envelope.AcceptResponse(response);
            return;
        }
        envelope.Accept(run.Response ?? (run.FirstError is { } error ? EnvelopeResults.Failed(type, error) : EnvelopeResults.Done(type)));
    }

    static Result Untyped(PublishRun run) {
        var envelope = run.Envelope;
        return run.FirstError is { } error ? ((Result)error).On(envelope) : Result.Success.On(envelope);
    }

    static Result<TResponse> Typed<TResponse>(PublishRun run) {
        var envelope = run.Envelope;
        var message = envelope.Message.GetType();
        if (envelope.State == EnvelopeState.Rejected) {
            return ((Result<TResponse>)envelope.Error!).On(envelope);
        }
        if (run.Response is { } response) {
            return response switch {
                Result<TResponse> value => value.On(envelope),
                _ when run.ResponderEnded => new Error(NoValueCode,
                    $"{message.FullName} returns {typeof(TResponse).Name}, and a step ended its run with EndRun(), "
                    + "so the publish has no value. To stop a message with a value, use Reject(error)."),
                { Error: { } error } => ((Result<TResponse>)error).On(envelope),
                _ => throw new InvalidOperationException(
                    $"The responder of {message.Name} returned {response.GetType().Name}, "
                    + $"and the sender expects Result<{typeof(TResponse).Name}>."),
            };
        }
        if (run.FirstError is { } failed) {
            return ((Result<TResponse>)failed).On(envelope);
        }
        if (typeof(TResponse) == typeof(Unit)) {
            return ((Result<TResponse>)(object)(Result<Unit>)Unit.Value).On(envelope);
        }
        return new Error(NoValueCode,
            $"{message.FullName} returns {typeof(TResponse).Name}, and its run ended before the responder, "
            + "so the publish has no value. To stop a message with a value, use Reject(error).");
    }

    PublishPlan PlanOf(Type message) => plans.GetOrAdd(message, m => PublishPlan.Of(
        m, appTypes.For(m), appTypes.CloseFailures(m), h => OwnersOf(h)[0], pipelines, fallback));

    IReadOnlyList<Pipeline> OwnersOf(RouteHandler handler) => owners.GetOrAdd(
        new HandlerKey(handler.Handler, handler.Message),
        key => [HandlerPlacement.OwnerOf(key.Handler, key.Message, pipelines, fallback)]);
}
