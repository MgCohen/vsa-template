namespace Umpire.Messages.Handlers;

using Microsoft.Extensions.DependencyInjection;
using Umpire.Messages.Contracts;

sealed class RunBehaviours {
    RunBehaviours(List<IValidation> validators, List<IBeforeCall> beforeHooks, List<IAfterCall> afterHooks) {
        Validators = validators;
        BeforeHooks = beforeHooks;
        AfterHooks = afterHooks;
    }

    internal static RunBehaviours None { get; } = new([], [], []);

    internal IReadOnlyList<IValidation> Validators { get; }

    internal IReadOnlyList<IBeforeCall> BeforeHooks { get; }

    internal IReadOnlyList<IAfterCall> AfterHooks { get; }

    internal static RunBehaviours At(
        MessageRoute route, Envelope envelope, TriggerScope? pipelineScope, Func<TriggerScope, bool> at) =>
        new(Pick<IValidation>(route.Validators, envelope, pipelineScope, at),
            Pick<IBeforeCall>(route.BeforeHooks, envelope, pipelineScope, at),
            Pick<IAfterCall>(route.AfterHooks, envelope, pipelineScope, at));

    internal static TriggerScope ScopeOf(IBehaviour behaviour, TriggerScope? pipelineScope) =>
        behaviour.Scope ?? pipelineScope ?? TriggerScope.EachHandler;

    internal RunBehaviours And(RunBehaviours other) =>
        new(Distinct(Validators, other.Validators), Distinct(BeforeHooks, other.BeforeHooks), Distinct(AfterHooks, other.AfterHooks));

    static List<T> Pick<T>(
        IReadOnlyList<Type> types, Envelope envelope, TriggerScope? pipelineScope, Func<TriggerScope, bool> at)
        where T : IBehaviour =>
        HighestFirst(types.Select(type => Resolve<T>(type, envelope)).Where(b => at(ScopeOf(b, pipelineScope))));

    static List<T> Distinct<T>(IReadOnlyList<T> first, IReadOnlyList<T> second) where T : IBehaviour =>
        HighestFirst(first.Concat(second.Where(b => !first.Any(f => f.GetType() == b.GetType()))));

    internal static List<T> HighestFirst<T>(IEnumerable<T> behaviours) where T : IBehaviour =>
        [.. behaviours.OrderByDescending(b => b.Priority)];

    internal static T Resolve<T>(Type type, Envelope envelope) =>
        (T)ActivatorUtilities.GetServiceOrCreateInstance(envelope.Services, type);
}
