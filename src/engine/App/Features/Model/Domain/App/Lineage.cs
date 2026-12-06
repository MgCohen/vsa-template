namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed class Lineage {
    readonly Dictionary<TypeRef, ArchType> byRef = [];
    readonly Dictionary<TypeRef, IReadOnlyList<TypeRef>> cache = [];

    public Lineage(IEnumerable<ArchType> types) {
        foreach (var type in types) {
            // A project that only uses a type writes an entry with no relations. The declaring entry has them.
            if (!byRef.TryGetValue(type.Ref, out var known) || known.Relations.Count == 0) {
                byRef[type.Ref] = type;
            }
        }
    }

    public static IEnumerable<TypeRef> BaseArgs(ArchType type) => type.Relations
        .Where(r => r.Kind is RelationKind.Base or RelationKind.Implements).SelectMany(r => r.Args);

    public IReadOnlyList<TypeRef> Of(ArchType type) {
        if (!cache.TryGetValue(type.Ref, out var lineage)) {
            var all = new[] { type.Ref }.Concat(Chain(type)).Concat(Targets(type, RelationKind.Implements));
            cache[type.Ref] = lineage = [.. all.Distinct()];
        }
        return lineage;
    }

    public bool Is(ArchType type, string fullName) => Of(type).Any(t => t.FullName == fullName);

    static TypeRef? BaseOf(ArchType type) => type.Relations.FirstOrDefault(r => r.Kind == RelationKind.Base)?.Target;

    static IEnumerable<TypeRef> Targets(ArchType type, RelationKind kind) =>
        type.Relations.Where(r => r.Kind == kind).Select(r => r.Target);

    IEnumerable<TypeRef> Chain(ArchType type) {
        var seen = new HashSet<TypeRef>();
        var next = BaseOf(type);
        while (next is { } target && seen.Add(target)) {
            yield return target;
            next = byRef.TryGetValue(target, out var known) ? BaseOf(known) : null;
        }
    }
}
