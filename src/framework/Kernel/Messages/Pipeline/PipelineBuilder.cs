namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

public sealed class PipelineBuilder<TMessage>() : PipelineBuilder(typeof(TMessage)) where TMessage : class;

public class PipelineBuilder {
    readonly Type message;
    readonly List<PipelineFilter> filters = [];
    readonly List<Type> handlers = [];
    readonly List<PipelineStep> beforeSteps = [];
    readonly List<PipelineStep> afterSteps = [];
    readonly List<AfterHandledCall> afterHandled = [];
    Type runner = typeof(InlineRunner);
    bool singleHandler;
    bool endsRun;
    bool acrossScopes;
    int priority;
    TriggerScope? triggerScope;
    ThrowStop? throwStop;
    bool fromOriginal;

    public PipelineBuilder(Type message) {
        this.message = message ?? throw new ArgumentNullException(nameof(message));
    }

    public PipelineBuilder SingleHandler() {
        singleHandler = true;
        return this;
    }

    public PipelineBuilder EndsRun() {
        endsRun = true;
        return this;
    }

    public PipelineBuilder AcrossScopes() {
        acrossScopes = true;
        return this;
    }

    public PipelineBuilder Scope(TriggerScope triggerScope) {
        this.triggerScope = triggerScope;
        return this;
    }

    public PipelineBuilder StopOnThrow(ThrowStop throwStop) {
        this.throwStop = throwStop;
        return this;
    }

    public PipelineBuilder FromOriginal() {
        fromOriginal = true;
        return this;
    }

    public PipelineBuilder SetPriority(int priority) {
        this.priority = priority;
        return this;
    }

    public PipelineBuilder Where<TKind, TBase>() where TKind : class where TBase : class =>
        Where<TKind>(typeof(TBase));

    public PipelineBuilder Where<TKind>(Type type) where TKind : class {
        var filter = new PipelineFilter(
            PipelineFilter.CheckKind(typeof(TKind)), type ?? throw new ArgumentNullException(nameof(type)), null);
        if (!filters.Contains(filter)) {
            filters.Add(filter);
        }
        return this;
    }

    public PipelineBuilder Filter<TKind>(Func<Type, bool> test) where TKind : class {
        filters.Add(new PipelineFilter(
            PipelineFilter.CheckKind(typeof(TKind)), null, test ?? throw new ArgumentNullException(nameof(test))));
        return this;
    }

    public PipelineBuilder Handlers<THandlerBase>() where THandlerBase : class =>
        Where<IHandler>(typeof(THandlerBase));

    public PipelineBuilder HandlersOf(Type handlerBase) => Where<IHandler>(handlerBase);

    public PipelineBuilder Except(Type handlerBase) {
        if (handlerBase is null) {
            throw new ArgumentNullException(nameof(handlerBase));
        }
        var filter = new PipelineFilter(typeof(IHandler), handlerBase, null, Refuses: true);
        if (!filters.Contains(filter)) {
            filters.Add(filter);
        }
        return this;
    }

    public PipelineBuilder Handlers(params Type[] handlers) {
        foreach (var handler in handlers ?? throw new ArgumentNullException(nameof(handlers))) {
            MessageTypes.OfHandler(handler);
            this.handlers.Add(handler);
        }
        return this;
    }

    public PipelineBuilder ValidatorsOf(params Type[] validatorBases) {
        foreach (var validatorBase in validatorBases ?? throw new ArgumentNullException(nameof(validatorBases))) {
            if (!IsValidatorBase(validatorBase)) {
                throw new ArgumentException(
                    $"{validatorBase?.FullName ?? "null"} is not a validator base. "
                    + "A validator base is an open generic type with one type parameter, the message, "
                    + "and it implements IValidation, for example Validator<>.",
                    nameof(validatorBases));
            }
            Where<IValidation>(validatorBase);
        }
        return this;
    }

    public PipelineBuilder AfterHandled<THandler>(Action<THandler> call) where THandler : class {
        if (call is null) {
            throw new ArgumentNullException(nameof(call));
        }
        if (!afterHandled.Exists(added => added.Repeats(typeof(THandler), call))) {
            afterHandled.Add(new AfterHandledCall(typeof(THandler), call, handler => call((THandler)handler)));
        }
        return this;
    }

    public PipelineBuilder Runner<TRunner>() where TRunner : IRunner {
        runner = typeof(TRunner);
        return this;
    }

    public PipelineBuilder BeforeStep<TStep>(int priority = Pipeline.ValidationPriority)
        where TStep : BeforeStep {
        AddOnce(beforeSteps, new PipelineStep(typeof(TStep), priority), "a before");
        return this;
    }

    public PipelineBuilder AfterStep<TStep>(int priority = Pipeline.ValidationPriority)
        where TStep : AfterStep {
        AddOnce(afterSteps, new PipelineStep(typeof(TStep), priority), "an after");
        return this;
    }

    public Pipeline Build(IServiceProvider services) =>
        Pipeline.Standalone(Definition(), services ?? throw new ArgumentNullException(nameof(services)));

    internal PipelineDefinition Definition() {
        List<Type> validatorBases = [.. filters
            .Where(f => f.Kind == typeof(IValidation) && f.Base is { IsGenericTypeDefinition: true })
            .Select(f => f.Base!)];
        return new(message, [.. filters], [.. handlers], [typeof(BeforeHook<>), typeof(AfterHook<>)],
            validatorBases.Count > 0 ? validatorBases : [typeof(Validator<>)], runner,
            [.. beforeSteps], [.. afterSteps], [.. afterHandled]) {
            SingleHandler = singleHandler,
            EndsRun = endsRun,
            AcrossScopes = acrossScopes,
            Priority = priority,
            TriggerScope = triggerScope,
            ThrowStop = throwStop,
            FromOriginal = fromOriginal,
        };
    }

    static bool IsValidatorBase(Type? type) =>
        type is { IsGenericTypeDefinition: true }
        && type.GetGenericArguments().Length == 1
        && typeof(IValidation).IsAssignableFrom(type);

    void AddOnce(List<PipelineStep> steps, PipelineStep step, string stage) {
        if (steps.Exists(added => added.Step == step.Step)) {
            throw new InvalidOperationException(
                $"{step.Step.FullName} is already {stage} step of the pipeline of {message.Name}. "
                + "Add each step one time.");
        }
        steps.Add(step);
    }
}
