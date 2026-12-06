namespace Umpire.CheckModel.Arch;

using Umpire.Architecture;

public sealed class Map {
    readonly Dictionary<TypeRef, Instance> byType = [];
    readonly HashSet<TypeRef> helpers = [];
    readonly Dictionary<TypeRef, IReadOnlyList<TypeRef>> neighbors = [];

    Map(
        IReadOnlyList<Part> parts,
        IReadOnlyList<Instance> instances,
        IReadOnlyList<TypeRef> unmapped,
        IEnumerable<TypeRef> helpers,
        IReadOnlyList<IReadOnlyList<TypeRef>> groups) {
        Parts = parts;
        Instances = instances;
        Unmapped = unmapped;
        foreach (var instance in instances) {
            byType[instance.Type] = instance;
        }
        this.helpers.UnionWith(helpers);
        foreach (var group in groups) {
            foreach (var type in group) {
                neighbors[type] = group;
            }
        }
    }

    public IReadOnlyList<Part> Parts { get; }
    public IReadOnlyList<Instance> Instances { get; }
    public IReadOnlyList<TypeRef> Unmapped { get; }

    public Instance? Of(TypeRef type) => byType.TryGetValue(type, out var instance) ? instance : null;

    public bool FollowsUser(TypeRef type) => helpers.Contains(type);

    public IReadOnlyList<TypeRef>? NeighborsOf(TypeRef type) =>
        neighbors.TryGetValue(type, out var group) ? group : null;

    internal static Map Of(IReadOnlyList<Part> parts, IReadOnlyList<SourceType> types, Binder binder) {
        var bound = new Dictionary<SourceType, Bound>();
        var unmapped = new List<TypeRef>();
        foreach (var type in types) {
            if (binder.Bind(type) is { } found) {
                bound[type] = found;
            } else if (!binder.IsInInnerBlock(type.File)) {
                unmapped.Add(type.Ref);
            }
        }
        var groups = binder.Follow(types, bound);
        var instances = types.Where(bound.ContainsKey)
            .Select(t => new Instance(t.Ref, bound[t].Part, bound[t].Path, binder.FilesOf(t))).ToList();
        var helpers = types.Where(t => bound.TryGetValue(t, out var b) && b.FollowsUser).Select(t => t.Ref);
        return new Map(parts, instances, unmapped, helpers, groups);
    }
}
