namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class FactsWriter {
    public static FactsDocument Document(ProjectFacts facts, FactsId id) => new(
        id, ProjectFacts.CurrentFormat, facts.ProjectFile, facts.NotCompiled,
        [.. facts.Files.Where(f => !f.IsGenerated && !f.HasType).Select(f => f.Path).Distinct().OrderBy(p => p, StringComparer.Ordinal)],
        facts.Types, facts.ReferenceOnly);

    public static IReadOnlyList<Relation> Sorted(IEnumerable<Relation> relations) => [.. relations
        .Distinct(new RelationEquality())
        .OrderBy(r => r.Kind).ThenBy(r => r.Target.ToString(), StringComparer.Ordinal)
        .ThenBy(r => r.Access?.ToString(), StringComparer.Ordinal)
        .ThenBy(r => r.Member, StringComparer.Ordinal)
        .ThenBy(r => string.Join(",", r.Args.Select(a => a.ToString())), StringComparer.Ordinal)];

    sealed class RelationEquality : IEqualityComparer<Relation> {
        public bool Equals(Relation? x, Relation? y) => x is not null && y is not null
            && x.Kind == y.Kind && x.Target == y.Target && x.Access == y.Access && x.Member == y.Member && x.Args.SequenceEqual(y.Args);

        public int GetHashCode(Relation obj) => obj.Kind.GetHashCode() ^ obj.Target.GetHashCode();
    }
}
