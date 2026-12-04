namespace Umpire.CheckModel;

static class TypeMerge {
    const string DefinitionSource = "the definition data";

    public static IReadOnlyList<MergedType> Of(IEnumerable<LoadedSnapshot> facts, DefinitionData? definition) {
        var merged = new Dictionary<TypeName, MergedType>();
        var order = new List<TypeName>();
        foreach (var loaded in facts) {
            var source = loaded.Snapshot.Project;
            foreach (var type in loaded.Snapshot.Files.SelectMany(f => f.Types)) {
                Add(merged, order, Entry(type, MergedData.Files, source));
            }
            foreach (var type in loaded.Snapshot.Externals ?? []) {
                Add(merged, order, Entry(type, MergedData.Relations, source));
            }
        }
        foreach (var type in definition?.Types ?? []) {
            Add(merged, order, new MergedType(type.TypeName, null, [], MergedData.Name, DefinitionSource));
        }
        return [.. order.Select(name => merged[name])];
    }

    public static MergedType Merge(MergedType one, MergedType other) {
        if (one.Base is { } first && other.Base is { } second && first.FullName != second.FullName) {
            throw new InvalidOperationException(
                $"{one.Name.FullName} ({one.Name.Assembly}) has two base types in the facts: {first.FullName} in {one.Source} and "
                + $"{second.FullName} in {other.Source}. Build the projects again, so that each facts file has the same type.");
        }
        var winner = HasMoreData(other, one) ? other : one;
        var loser = ReferenceEquals(winner, one) ? other : one;
        return winner with {
            Base = winner.Base ?? loser.Base,
            Bases = [.. winner.Bases.Concat(loser.Bases).Distinct()],
        };
    }

    static bool HasMoreData(MergedType one, MergedType other) =>
        one.Data > other.Data || one.Data == other.Data && one.Bases.Count > other.Bases.Count;

    static MergedType Entry(TypeFacts type, MergedData data, string source) =>
        new(type.Name, type.Content.Base is { Types.Count: > 0 } shape ? shape.Types[0] : null, type.Content.Bases, data, source);

    static void Add(Dictionary<TypeName, MergedType> merged, List<TypeName> order, MergedType entry) {
        if (merged.TryGetValue(entry.Name, out var known)) {
            merged[entry.Name] = Merge(known, entry);
            return;
        }
        merged.Add(entry.Name, entry);
        order.Add(entry.Name);
    }
}
