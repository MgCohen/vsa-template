namespace Umpire.Messages.Handlers;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed record PipelineDefinition(
    Type Message,
    IReadOnlyList<PipelineFilter> Filters,
    IReadOnlyList<Type> Handlers,
    IReadOnlyList<Type> HookBases,
    IReadOnlyList<Type> ValidatorBases,
    Type Runner,
    IReadOnlyList<PipelineStep> BeforeSteps,
    IReadOnlyList<PipelineStep> AfterSteps,
    IReadOnlyList<AfterHandledCall> AfterHandled) : IDispatchClose {
    public bool SingleHandler { get; init; }
    public bool EndsRun { get; init; }
    public bool AcrossScopes { get; init; }
    public bool DefaultValidators { get; init; }
    public int Priority { get; init; }

    public IReadOnlyList<Type> ClosedServices => [typeof(IHandler<,>), typeof(IHandler<>), .. ValidatorBases, .. HookBases];

    internal static IReadOnlyList<PipelineDefinition> SharedStagesOnFirst(
        IEnumerable<PipelineDefinition> definitions, IEnumerable<AddedStep> added) {
        List<AddedStep> steps = [.. added];
        var first = new HashSet<Type>();
        return [.. definitions.Select(d => first.Add(d.Message) ? d.With(steps) : d.Follower())];
    }

    internal static PipelineDefinition Default() =>
        new(typeof(IMessage), [], [], [], [], typeof(InlineRunner), [], [], []) {
            EndsRun = true,
        };

    internal IReadOnlyList<Type> HandlerBases =>
        [.. Filters.Where(f => !f.Refuses && f.AppliesTo(typeof(IHandler))).Select(f => f.Base).OfType<Type>()];

    internal Acceptance Accepts(Type kind, Type behaviour) =>
        kind == typeof(IHandler) && IsListed(behaviour)
            ? Acceptance.Match
            : PipelineFilter.Of(Filters, kind, behaviour);

    internal string FilterText => Filters.Count == 0 ? "no filter" : string.Join(", ", Filters.Select(f => f.Text));

    bool IsListed(Type handler) =>
        Handlers.Contains(handler) || (handler.IsGenericType && Handlers.Contains(handler.GetGenericTypeDefinition()));

    internal bool Takes(Type handler) => Accepts(typeof(IHandler), handler) != Acceptance.Refuse;

    internal bool Routes(Type message) => PipelineFilter.Of(Filters, typeof(IMessage), message) != Acceptance.Refuse;

    internal bool SameTargetAs(PipelineDefinition other) =>
        other.Message == Message
        && !Filters.Any(f => f.Test is not null) && !other.Filters.Any(f => f.Test is not null)
        && Bases(Filters).SetEquals(Bases(other.Filters));

    internal PipelineDefinition With(IEnumerable<AddedStep> added) {
        List<AddedStep> all = [.. added];
        return all.Count == 0 ? this : this with {
            BeforeSteps = [.. BeforeSteps, .. all.Where(a => a.Before && !BeforeSteps.Any(s => s.Step == a.Step.Step)).Select(a => a.Step)],
            AfterSteps = [.. AfterSteps, .. all.Where(a => !a.Before && !AfterSteps.Any(s => s.Step == a.Step.Step)).Select(a => a.Step)],
        };
    }

    static HashSet<PipelineFilter> Bases(IEnumerable<PipelineFilter> filters) => [.. filters];

    PipelineDefinition Follower() => this with { HookBases = [], ValidatorBases = DefaultValidators ? [] : ValidatorBases };
}
