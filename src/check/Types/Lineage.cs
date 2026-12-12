namespace Umpire.Architecture;

using System.Collections.Generic;
using System.Linq;

public sealed class Lineage {
    readonly Dictionary<TypeRef, ArchType> byRef = [];
    readonly Dictionary<TypeRef, IReadOnlyList<TypeRef>> cache = [];

    public Lineage(IEnumerable<ArchType> types) {
        foreach (var type in types) {
            if (!byRef.TryGetValue(type.Ref, out var known) || IsUseOnlyEntry(known)) {
                byRef[type.Ref] = type;
            }
        }
    }

    public static IEnumerable<TypeRef> BaseArgs(ArchType type) => type.Relations
        .Where(r => r.Kind is RelationKind.Base or RelationKind.Implements).SelectMany(r => r.Args);

    public IEnumerable<TypeRef> ChainArgs(ArchType type) => BaseArgs(type)
        .Concat(Chain(type).Select(Known).OfType<ArchType>().SelectMany(BaseArgs));

    public IReadOnlyList<TypeRef> Of(ArchType type) {
        if (!cache.TryGetValue(type.Ref, out var lineage)) {
            var chain = Chain(type).ToList();
            var interfaces = new[] { type }.Concat(chain.Select(Known).OfType<ArchType>())
                .SelectMany(known => Targets(known, RelationKind.Implements));
            var all = new[] { type.Ref }.Concat(chain).Concat(interfaces);
            cache[type.Ref] = lineage = [.. all.Distinct()];
        }
        return lineage;
    }

    public bool Is(ArchType type, string fullName) => Of(type).Any(t => t.FullName == fullName);

    static bool IsUseOnlyEntry(ArchType type) => type.Relations.Count == 0;

    static TypeRef? BaseOf(ArchType type) => type.Relations.FirstOrDefault(r => r.Kind == RelationKind.Base)?.Target;

    static IEnumerable<TypeRef> Targets(ArchType type, RelationKind kind) =>
        type.Relations.Where(r => r.Kind == kind).Select(r => r.Target);

    ArchType? Known(TypeRef target) => byRef.TryGetValue(target, out var known) ? known : null;

    IEnumerable<TypeRef> Chain(ArchType type) {
        var seen = new HashSet<TypeRef>();
        var next = BaseOf(type);
        while (next is { } target && seen.Add(target)) {
            yield return target;
            next = Known(target) is { } known ? BaseOf(known) : null;
        }
    }
}
