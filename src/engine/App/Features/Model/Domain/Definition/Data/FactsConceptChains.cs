namespace Umpire.CheckModel;

public sealed class FactsConceptChains : IConceptChains {
    readonly Lazy<Dictionary<string, IReadOnlyList<string>>> known;
    readonly Func<string, Snapshot?> library;
    readonly IConceptChains? given;
    readonly Dictionary<string, Snapshot?> libraries = new(StringComparer.Ordinal);

    public FactsConceptChains(Func<IEnumerable<Snapshot>> snapshots, Func<string, Snapshot?> library, IConceptChains? given = null) {
        known = new(() => Index(snapshots()));
        this.library = library;
        this.given = given;
    }

    public IReadOnlyList<string>? BasesOf(TypeName concept) {
        if (known.Value.TryGetValue(concept.FullName, out var bases)) {
            return bases;
        }
        if (!libraries.TryGetValue(concept.Assembly, out var facts)) {
            libraries[concept.Assembly] = facts = library(concept.Assembly);
        }
        return facts is not null && TypesOf(facts).FirstOrDefault(t => t.Name.FullName == concept.FullName) is { } type
            ? BasesOf(type)
            : given?.BasesOf(concept);
    }

    static Dictionary<string, IReadOnlyList<string>> Index(IEnumerable<Snapshot> snapshots) {
        var index = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal);
        var all = snapshots.ToList();
        foreach (var type in all.SelectMany(s => s.Files.SelectMany(f => f.Types)).Concat(all.SelectMany(s => s.Externals ?? []))) {
            if (!index.ContainsKey(type.Name.FullName)) {
                index[type.Name.FullName] = BasesOf(type);
            }
        }
        return index;
    }

    static IEnumerable<TypeFacts> TypesOf(Snapshot snapshot) =>
        snapshot.Files.SelectMany(f => f.Types).Concat(snapshot.Externals ?? []);

    static IReadOnlyList<string> BasesOf(TypeFacts type) =>
        [.. new[] { type.Name.FullName }.Concat(type.Content.Bases.Select(b => b.FullName)).Distinct()];
}
