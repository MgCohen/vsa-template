namespace Umpire.CheckModel;

public sealed class FactsConceptChains : IConceptChains {
    readonly Lazy<ChainIndex> known;
    readonly Func<string, Snapshot?> library;
    readonly IConceptChains? given;
    readonly Dictionary<string, Snapshot?> libraries = new(StringComparer.Ordinal);

    public FactsConceptChains(Func<IEnumerable<Snapshot>> snapshots, Func<string, Snapshot?> library, IConceptChains? given = null) {
        known = new(() => ChainIndex.Of(snapshots()));
        this.library = library;
        this.given = given;
    }

    public IReadOnlyList<string>? BasesOf(TypeName concept) {
        if (given?.BasesOf(concept) is { } exact) {
            return exact;
        }
        if (known.Value.Find(concept) is { } bases) {
            return bases;
        }
        if (!libraries.TryGetValue(concept.Assembly, out var facts)) {
            libraries[concept.Assembly] = facts = library(concept.Assembly);
        }
        return facts is not null && TypesOf(facts).FirstOrDefault(t => t.Name.FullName == concept.FullName) is { } type
            ? BasesOf(type)
            : null;
    }

    static IEnumerable<TypeFacts> TypesOf(Snapshot snapshot) =>
        snapshot.Files.SelectMany(f => f.Types).Concat(snapshot.Externals ?? []);

    static IReadOnlyList<string> BasesOf(TypeFacts type) =>
        [.. new[] { type.Name.FullName }.Concat(type.Content.Bases.Select(b => b.FullName)).Distinct()];

    sealed class ChainIndex {
        readonly Dictionary<TypeName, IReadOnlyList<string>> byType = [];
        readonly Dictionary<string, IReadOnlyList<string>> byName = new(StringComparer.Ordinal);

        public static ChainIndex Of(IEnumerable<Snapshot> snapshots) {
            var index = new ChainIndex();
            var all = snapshots.ToList();
            foreach (var type in all.SelectMany(s => s.Files.SelectMany(f => f.Types)).Concat(all.SelectMany(s => s.Externals ?? []))) {
                var bases = BasesOf(type);
                if (!index.byType.ContainsKey(type.Name)) {
                    index.byType[type.Name] = bases;
                }
                if (!index.byName.ContainsKey(type.Name.FullName)) {
                    index.byName[type.Name.FullName] = bases;
                }
            }
            return index;
        }

        public IReadOnlyList<string>? Find(TypeName concept) =>
            concept.Assembly is { Length: > 0 } && byType.TryGetValue(concept, out var exact) ? exact
            : byName.TryGetValue(concept.FullName, out var bases) ? bases
            : null;
    }
}
