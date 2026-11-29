namespace Umpire.Messages.Handlers;

using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Umpire.Kernels;
using Umpire.Messages.Contracts;
using Umpire.Utility;

public sealed class Pipeline {
    public const int ValidationPriority = 0;

    readonly IServiceProvider services;
    readonly IRunner runner;
    readonly AppTypes? types;
    readonly IReadOnlyList<AfterHandledCall> afterHandled;
    readonly ConcurrentDictionary<Type, MessageRoute> routes = new();
    readonly ConcurrentDictionary<(Type Message, Type Handler), IHandlerCall?> calls = new();
    HandlerSource? own;

    internal Pipeline(PipelineDefinition definition, IServiceProvider services, IReadOnlyList<AfterHandledCall> globalAfterHandled) {
        Definition = definition;
        this.services = services;
        types = services.GetService<AppTypes>();
        afterHandled = [.. definition.AfterHandled, .. globalAfterHandled];
        runner = CreateRunner(definition, services);
    }

    internal PipelineDefinition Definition { get; }

    internal Type Message => Definition.Message;

    internal bool Single => Definition.SingleHandler;

    public async Task<Result<TResult>> SendAsync<TResult>(object message, CancellationToken ct = default) {
        if (message is null) {
            throw new ArgumentNullException(nameof(message));
        }
        var source = own ??= OwnHandlers();
        var found = source.For(message.GetType());
        var handlers = Single ? HandlerSource.Nearest(found, message.GetType()) : found;
        var envelope = await RunAsync(message, services, ct, handlers, [], source.CloseFailures(message.GetType()));
        return EnvelopeResults.Of<TResult>(envelope);
    }

    internal static Pipeline Standalone(PipelineDefinition definition, IServiceProvider services) {
        definition.Handlers.Where(h => h.IsGenericTypeDefinition).ToList().ForEach(MessageTypes.CheckOpenHandler);
        return new(definition, services, []);
    }

    internal async Task<Envelope> RunAsync(
        object message, IServiceProvider scope, CancellationToken ct, IReadOnlyList<RouteHandler> handlers,
        HashSet<object> ran, IReadOnlyList<string> closeFailures) {
        if (!MessageTypes.Reaches(message.GetType(), Definition.Message)) {
            throw new ArgumentException(
                $"{message.GetType().FullName} is not a {Definition.Message.Name}, "
                + "so this pipeline cannot run it.",
                nameof(message));
        }
        var route = routes.GetOrAdd(message.GetType(), Route);
        var envelope = route.Create(message, CurrentEnvelope.Value, scope, ct);
        var run = new PipelineRun(this, route, handlers, ran, closeFailures);
        await runner.RunAsync(envelope, run.ExecuteAsync);
        return envelope;
    }

    internal async Task<IMessageResult> CallAsync(RouteHandler handler, object instance, Envelope envelope) {
        var call = calls.GetOrAdd((handler.Message, handler.Handler), _ => CallFor(handler)) ?? throw NoCall(handler);
        var result = await call.CallAsync(instance, envelope);
        foreach (var after in afterHandled.Where(after => after.Handler.IsInstanceOfType(instance))) {
            after.Call(instance);
        }
        return result;
    }

    static IRunner CreateRunner(PipelineDefinition definition, IServiceProvider services) {
        try {
            return (IRunner)ActivatorUtilities.CreateInstance(services, definition.Runner);
        } catch (InvalidOperationException e) {
            throw new InvalidOperationException(
                $"The pipeline of {definition.Message.Name} cannot create its runner {definition.Runner.FullName}: "
                + $"{e.Message} Register each service of the runner constructor, "
                + "or give the runner a public constructor.", e);
        }
    }

    IHandlerCall? CallFor(RouteHandler handler) =>
        Definition.Calls
            .SelectMany(open => HandlerCalls.Close(open, handler.Handler, handler.Message))
            .Select(closed => (IHandlerCall?)Activator.CreateInstance(closed))
            .FirstOrDefault();

    InvalidOperationException NoCall(RouteHandler handler) =>
        new($"The pipeline of {Definition.Message.Name} has no call for {handler.Handler.FullName}, "
            + $"the handler of {handler.Message.Name}. "
            + "Add the call of its handler kind to the pipeline, for example CallsCommandHandlers(), "
            + "or Calls(typeof(...)) with a HandlerCall<THandler, TMessage> that fits the handler.");

    HandlerSource OwnHandlers() => new(Definition.HandlerBases.SelectMany(HandlersOf).Concat(Definition.Handlers));

    IEnumerable<Type> HandlersOf(Type handlerBase) =>
        types is null
            ? throw new InvalidOperationException(
                $"HandlersOf({handlerBase.Name}) needs the module types, and these services have none. "
                + "Build the pipeline from the services of an Umpire app, "
                + "or list the handlers with Handlers(typeof(...)).")
            : MessageScan.Handlers(types).Where(h => MessageTypes.DerivesFrom(h, handlerBase));

    static Type[] ByName(IEnumerable<ServiceImplementation> found, Type message) =>
        [.. MessageTypes.NearestPerDefinition(
                MessageTypes.NearestFirst(
                    found.Where(t => MessageTypes.Applies(MessageOf(t), message)), MessageOf),
                t => t.Implementation,
                MessageOf)
            .Select(t => t.Implementation)
            .Distinct()
            .OrderBy(t => t.FullName, StringComparer.Ordinal)];

    static Type MessageOf(ServiceImplementation found) => found.Service.GetGenericArguments()[0];

    static List<PipelineStep> Steps(IReadOnlyList<PipelineStep> steps, Type typedStepBase, Type message) =>
        [.. steps.Where(step => MessageTypes.Applies(MessageTypes.OfStep(step.Step, typedStepBase), message))];

    static Type[] LowestFirst(IEnumerable<PipelineStep> steps) =>
        [.. steps.OrderBy(step => step.Priority).Select(step => step.Step)];

    static Type[] HighestFirst(IEnumerable<PipelineStep> steps) =>
        [.. steps.OrderByDescending(step => step.Priority).Select(step => step.Step)];

    IReadOnlyList<ServiceImplementation> Found(Type genericBase) =>
        types?.Implementations(genericBase) ?? [];

    IEnumerable<ServiceImplementation> FoundFor(Type genericBase, Type message) =>
        Found(genericBase).Concat((types?.OpenImplementations(genericBase) ?? [])
            .SelectMany(open => ClosedFor(open, genericBase, message)));

    static IEnumerable<ServiceImplementation> ClosedFor(ServiceImplementation open, Type genericBase, Type message) =>
        MessageTypes.Closed(open.Implementation, open.Service.GetGenericArguments()[0], message)
            .Select(closed => (ClosedBase.Of(closed, genericBase) ?? ClosedBase.InterfaceOf(closed, genericBase)) is { } service
                ? new ServiceImplementation(service, closed)
                : null)
            .OfType<ServiceImplementation>();

    MessageRoute Route(Type message) {
        var hooks = Definition.HookBases.SelectMany(b => FoundFor(b, message)).ToList();
        var beforeSteps = Steps(Definition.BeforeSteps, typeof(BeforeStep<>), message);
        return new MessageRoute(message) {
            BeforeValidationSteps = LowestFirst(beforeSteps.Where(step => step.Priority < ValidationPriority)),
            Validators = ByName(Definition.ValidatorBases.SelectMany(b => FoundFor(b, message)), message),
            BeforeSteps = LowestFirst(beforeSteps.Where(step => step.Priority >= ValidationPriority)),
            BeforeHooks = ByName(hooks.Where(h => typeof(IBeforeCall).IsAssignableFrom(h.Implementation)), message),
            AfterHooks = ByName(hooks.Where(h => typeof(IAfterCall).IsAssignableFrom(h.Implementation)), message),
            AfterSteps = HighestFirst(Steps(Definition.AfterSteps, typeof(AfterStep<>), message)),
        };
    }
}
