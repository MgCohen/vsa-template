namespace Umpire.Messages.Handlers;

sealed record ScopedType(Type Type, int Priority);

sealed record ScopeLists(
    IReadOnlyList<ScopedType> Validators, IReadOnlyList<ScopedType> BeforeHooks, IReadOnlyList<ScopedType> AfterHooks) {
    internal static ScopeLists None { get; } = new([], [], []);

    internal ScopeLists And(ScopeLists other) =>
        new(Union(Validators, other.Validators), Union(BeforeHooks, other.BeforeHooks), Union(AfterHooks, other.AfterHooks));

    static List<ScopedType> Union(IReadOnlyList<ScopedType> first, IReadOnlyList<ScopedType> second) =>
        [.. first.Concat(second.Where(s => !first.Any(f => f.Type == s.Type))).OrderByDescending(s => s.Priority)];
}
