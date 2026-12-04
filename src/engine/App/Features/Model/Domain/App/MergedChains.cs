namespace Umpire.CheckModel;

sealed class MergedChains : IConceptChains {
    readonly Dictionary<string, MergedType> byName = new(StringComparer.Ordinal);
    readonly Func<string, Snapshot?> library;
    readonly IConceptChains? bridge;
    readonly Dictionary<string, Snapshot?> libraries = new(StringComparer.Ordinal);

    public MergedChains(IReadOnlyList<MergedType> types, Func<string, Snapshot?> library, IConceptChains? bridge) {
        foreach (var type in types.Where(t => t.Data != MergedData.Name)) {
            if (!byName.TryGetValue(type.Name.FullName, out var known) || type.Data > known.Data) {
                byName[type.Name.FullName] = type;
            }
        }
        this.library = library;
        this.bridge = bridge;
    }

    public IReadOnlyList<string>? BasesOf(TypeName concept) {
        if (byName.ContainsKey(concept.FullName)) {
            return Chain(concept.FullName);
        }
        if (!libraries.TryGetValue(concept.Assembly, out var facts)) {
            libraries[concept.Assembly] = facts = library(concept.Assembly);
        }
        return facts is not null && TypesOf(facts).FirstOrDefault(t => t.Name.FullName == concept.FullName) is { } type
            ? [.. new[] { type.Name.FullName }.Concat(type.Content.Bases.Select(b => b.FullName)).Distinct()]
            : bridge?.BasesOf(concept);
    }

    List<string> Chain(string concept) {
        var chain = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var next = new Queue<string>([concept]);
        while (next.Count > 0) {
            var name = next.Dequeue();
            if (!seen.Add(name)) {
                continue;
            }
            chain.Add(name);
            if (!byName.TryGetValue(name, out var type)) {
                continue;
            }
            foreach (var other in type.Base is { } direct ? new[] { direct }.Concat(type.Bases) : type.Bases) {
                next.Enqueue(other.FullName);
            }
        }
        return chain;
    }

    static IEnumerable<TypeFacts> TypesOf(Snapshot snapshot) =>
        snapshot.Files.SelectMany(f => f.Types).Concat(snapshot.Externals ?? []);
}
