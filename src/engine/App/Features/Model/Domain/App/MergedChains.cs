namespace Umpire.CheckModel;

sealed class MergedChains : IConceptChains {
    readonly Dictionary<TypeName, MergedType> byType = [];
    readonly Dictionary<string, MergedType> byName = new(StringComparer.Ordinal);
    readonly Func<string, ProjectFacts?> library;
    readonly IConceptChains? bridge;
    readonly Dictionary<string, ProjectFacts?> libraries = new(StringComparer.Ordinal);

    public MergedChains(IReadOnlyList<MergedType> types, Func<string, ProjectFacts?> library, IConceptChains? bridge) {
        foreach (var type in types.Where(t => t.Data != MergedData.Name)) {
            byType[type.Name] = type;
            if (!byName.TryGetValue(type.Name.FullName, out var known) || type.Data > known.Data
                || (type.Data == known.Data && string.CompareOrdinal(type.Name.Assembly, known.Name.Assembly) < 0)) {
                byName[type.Name.FullName] = type;
            }
        }
        this.library = library;
        this.bridge = bridge;
    }

    public IReadOnlyList<string>? BasesOf(TypeName concept) {
        if (bridge?.BasesOf(concept) is { } exact) {
            return exact;
        }
        if (Find(concept) is { } known) {
            return Chain(known);
        }
        if (!libraries.TryGetValue(concept.Assembly, out var facts)) {
            libraries[concept.Assembly] = facts = library(concept.Assembly);
        }
        return facts is not null && TypesOf(facts).FirstOrDefault(t => t.Name.FullName == concept.FullName) is { } type
            ? [.. new[] { type.Name.FullName }.Concat(type.Content.Bases.Select(b => b.FullName)).Distinct()]
            : null;
    }

    MergedType? Find(TypeName name) =>
        name.Assembly is { Length: > 0 } && byType.TryGetValue(name, out var exact) ? exact
        : byName.TryGetValue(name.FullName, out var type) ? type
        : null;

    List<string> Chain(MergedType concept) {
        var chain = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var next = new Queue<TypeName>([concept.Name]);
        while (next.Count > 0) {
            var name = next.Dequeue();
            if (!seen.Add(name.FullName)) {
                continue;
            }
            chain.Add(name.FullName);
            if (Find(name) is not { } type) {
                continue;
            }
            foreach (var other in type.Base is { } direct ? new[] { direct }.Concat(type.Bases) : type.Bases) {
                next.Enqueue(other);
            }
        }
        return chain;
    }

    static IEnumerable<TypeFacts> TypesOf(ProjectFacts facts) =>
        facts.Files.SelectMany(f => f.Types).Concat(facts.Externals ?? []);
}
