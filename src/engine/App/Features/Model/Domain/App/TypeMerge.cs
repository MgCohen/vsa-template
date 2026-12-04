namespace Umpire.CheckModel;

static class TypeMerge {
    const string DefinitionSource = "the definition data";

    public static MergedFacts Of(IEnumerable<LoadedFacts> facts, DefinitionData? definition, Func<LoadedFacts, string>? sourceOf = null) {
        var merged = new Dictionary<TypeName, MergedType>();
        var order = new List<TypeName>();
        var conflicts = new List<BaseConflict>();
        foreach (var loaded in facts) {
            var source = sourceOf?.Invoke(loaded) ?? loaded.ProjectFacts.Project;
            foreach (var type in loaded.ProjectFacts.Files.SelectMany(f => f.Types)) {
                Add(merged, order, conflicts, Entry(type, MergedData.Files, source));
            }
            foreach (var type in loaded.ProjectFacts.Externals ?? []) {
                Add(merged, order, conflicts, Entry(type, MergedData.Relations, source));
            }
        }
        foreach (var type in definition?.Types ?? []) {
            Add(merged, order, conflicts, new MergedType(type.TypeName, null, [], MergedData.Name, DefinitionSource));
        }
        return new MergedFacts([.. order.Select(name => merged[name])], conflicts);
    }

    public static MergedType Merge(MergedType one, MergedType other) {
        if (one.Data == MergedData.Files) {
            return one;
        }
        if (other.Data == MergedData.Files) {
            return other;
        }
        var winner = HasMoreData(other, one) ? other : one;
        var loser = ReferenceEquals(winner, one) ? other : one;
        return winner with {
            Base = winner.Base ?? loser.Base,
            Bases = [.. winner.Bases.Concat(loser.Bases).Distinct()],
        };
    }

    static BaseConflict? ConflictOf(MergedType one, MergedType other) {
        if (one.Base is not { } first || other.Base is not { } second || first.FullName == second.FullName) {
            return null;
        }
        var kept = Merge(one, other);
        var lost = ReferenceEquals(kept, other) ? one : other;
        return new BaseConflict(one.Name, kept.Base!, kept.Source, lost.Base!, lost.Source);
    }

    static bool HasMoreData(MergedType one, MergedType other) =>
        one.Data > other.Data || one.Data == other.Data && one.Bases.Count > other.Bases.Count;

    static MergedType Entry(TypeFacts type, MergedData data, string source) =>
        new(type.Name, type.Content.Base is { Types.Count: > 0 } shape ? shape.Types[0] : null, type.Content.Bases, data, source);

    static void Add(Dictionary<TypeName, MergedType> merged, List<TypeName> order, List<BaseConflict> conflicts, MergedType entry) {
        if (merged.TryGetValue(entry.Name, out var known)) {
            if (ConflictOf(known, entry) is { } conflict) {
                conflicts.Add(conflict);
            }
            merged[entry.Name] = Merge(known, entry);
            return;
        }
        merged.Add(entry.Name, entry);
        order.Add(entry.Name);
    }
}
