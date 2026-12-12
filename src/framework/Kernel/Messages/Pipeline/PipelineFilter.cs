namespace Umpire.Messages.Handlers;

using Umpire.Messages.Contracts;

sealed record PipelineFilter(Type Kind, Type? Base, Func<Type, bool>? Test, bool Refuses = false) {
    internal static readonly IReadOnlyList<Type> BehaviourKinds =
        [typeof(IHandler), typeof(IValidation), typeof(IBeforeCall), typeof(IAfterCall)];

    internal bool AppliesTo(Type kind) => Kind == kind || (Kind == typeof(IBehaviour) && kind != typeof(IMessage));

    internal static Acceptance Of(IEnumerable<PipelineFilter> filters, Type kind, Type type) {
        List<PipelineFilter> all = [.. filters.Where(f => f.AppliesTo(kind))];
        if (all.Exists(f => f.Refuses && f.Base is { } refused && MessageTypes.DerivesFrom(type, refused))) {
            return Acceptance.Refuse;
        }
        List<PipelineFilter> own = [.. all.Where(f => !f.Refuses)];
        if (own.Count == 0) {
            return Acceptance.Catch;
        }
        List<Type> bases = [.. own.Select(f => f.Base).OfType<Type>()];
        var accepted = (bases.Count == 0 || bases.Exists(b => MessageTypes.DerivesFrom(type, b)))
            && own.Select(f => f.Test).OfType<Func<Type, bool>>().All(test => test(type));
        return accepted ? Acceptance.Match : Acceptance.Refuse;
    }

    internal string Text =>
        Refuses ? $"Except({TypeText.Of(Base!)})"
        : Base is { } type ? $"Where<{Kind.Name}>({TypeText.Of(type)})"
        : $"Filter<{Kind.Name}>";

    internal static Type CheckKind(Type kind) =>
        kind == typeof(IBehaviour) || kind == typeof(IMessage) || BehaviourKinds.Contains(kind)
            ? kind
            : throw new ArgumentException(
                $"{kind.FullName} is not a kind of a pipeline filter. "
                + "Use IBehaviour, IHandler, IValidation, IBeforeCall, IAfterCall or IMessage.",
                nameof(kind));
}
