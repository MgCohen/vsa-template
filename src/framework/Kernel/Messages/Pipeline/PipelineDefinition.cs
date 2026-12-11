namespace Umpire.Messages.Handlers;

using Umpire.Kernels;
using Umpire.Messages.Contracts;

sealed record PipelineDefinition(
    Type Message,
    IReadOnlyList<Type> HandlerBases,
    IReadOnlyList<Type> Handlers,
    IReadOnlyList<Type> HookBases,
    IReadOnlyList<Type> ValidatorBases,
    Type Runner,
    IReadOnlyList<PipelineStep> BeforeSteps,
    IReadOnlyList<PipelineStep> AfterSteps,
    IReadOnlyList<Type> Calls,
    IReadOnlyList<AfterHandledCall> AfterHandled) : IDispatchClose {
    public bool SingleHandler { get; init; }
    public bool EndsRun { get; init; }
    public bool AcrossScopes { get; init; }
    public bool DefaultValidators { get; init; }
    public IReadOnlyList<Type> ExceptBases { get; init; } = [];

    public IReadOnlyList<Type> ClosedServices => [typeof(IHandler<,>), .. ValidatorBases, .. HookBases];

    internal static IReadOnlyList<PipelineDefinition> SharedStagesOnFirst(
        IEnumerable<PipelineDefinition> definitions, IEnumerable<AddedStep> added) {
        List<AddedStep> steps = [.. added];
        var first = new HashSet<Type>();
        return [.. definitions.Select(d => first.Add(d.Message) ? d.With(steps) : d.Follower())];
    }

    internal static PipelineDefinition Default(IReadOnlyList<Type> calls) =>
        new(typeof(IMessage<>), [], [], [], [], typeof(InlineRunner), [], [], calls, []) {
            EndsRun = true,
        };

    internal bool Takes(Type handler) =>
        (HandlerBases.Count == 0 || HandlerBases.Any(b => MessageTypes.DerivesFrom(handler, b)))
        && !ExceptBases.Any(b => MessageTypes.DerivesFrom(handler, b));

    internal bool Overlaps(PipelineDefinition other) =>
        other.Message == Message
        && (HandlerBases.Count == 0 || other.HandlerBases.Count == 0
            || HandlerBases.Intersect(other.HandlerBases).Any());

    internal PipelineDefinition With(IEnumerable<AddedStep> added) {
        List<AddedStep> all = [.. added];
        return all.Count == 0 ? this : this with {
            BeforeSteps = [.. BeforeSteps, .. all.Where(a => a.Before && !BeforeSteps.Any(s => s.Step == a.Step.Step)).Select(a => a.Step)],
            AfterSteps = [.. AfterSteps, .. all.Where(a => !a.Before && !AfterSteps.Any(s => s.Step == a.Step.Step)).Select(a => a.Step)],
        };
    }

    PipelineDefinition Follower() => this with { HookBases = [], ValidatorBases = DefaultValidators ? [] : ValidatorBases };
}
