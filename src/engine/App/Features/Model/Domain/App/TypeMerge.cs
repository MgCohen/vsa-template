namespace Umpire.CheckModel;

using Umpire.Architecture;

static class TypeMerge {
    const string DefinitionSource = "the definition data";

    static readonly HashSet<string> SpecialBases = ["System.Object", "System.ValueType", "System.Enum", "System.Delegate", "System.MulticastDelegate"];

    public static MergedFacts Of(IEnumerable<LoadedFacts> facts, DefinitionData? definition, Func<LoadedFacts, string>? sourceOf = null) {
        var merged = new Dictionary<TypeName, MergedType>();
        var order = new List<TypeName>();
        var conflicts = new List<BaseConflict>();
        foreach (var loaded in facts) {
            var source = sourceOf?.Invoke(loaded) ?? loaded.ProjectFacts.Project;
            var lineage = new Lineage(loaded.ProjectFacts.Types.Select(t => t.Type));
            foreach (var type in loaded.ProjectFacts.Local) {
                Add(merged, order, conflicts, Entry(type, lineage, MergedData.Files, source));
            }
            foreach (var type in loaded.ProjectFacts.Externals) {
                Add(merged, order, conflicts, Entry(type, lineage, MergedData.Relations, source));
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

    static MergedType Entry(FactsEntry type, Lineage lineage, MergedData data, string source) =>
        new(type.TypeName, BaseOf(type), [.. lineage.Of(type.Type).Select(NameOf)], data, source);

    static TypeName? BaseOf(FactsEntry type) =>
        type.Relations.FirstOrDefault(r => r.Kind == RelationKind.Base)?.Target is { } direct && !SpecialBases.Contains(direct.FullName)
            ? NameOf(direct)
            : null;

    static TypeName NameOf(TypeRef type) => new(type.FullName, type.Assembly);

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
