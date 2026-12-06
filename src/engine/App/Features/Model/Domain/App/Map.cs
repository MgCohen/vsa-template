namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed class Map {
    readonly Dictionary<TypeRef, Instance> byType = [];
    readonly HashSet<TypeRef> helpers = [];
    readonly Dictionary<TypeRef, IReadOnlyList<TypeRef>> neighbors = [];

    Map(
        IReadOnlyList<Instance> instances,
        IEnumerable<TypeRef> helpers,
        IReadOnlyList<IReadOnlyList<TypeRef>> groups,
        IReadOnlyList<SharedFolder> conflicts) {
        Conflicts = conflicts;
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

    public IReadOnlyList<SharedFolder> Conflicts { get; }

    public Instance? Of(TypeRef type) => byType.TryGetValue(type, out var instance) ? instance : null;

    public bool FollowsUser(TypeRef type) => helpers.Contains(type);

    public IReadOnlyList<TypeRef>? NeighborsOf(TypeRef type) =>
        neighbors.TryGetValue(type, out var group) ? group : null;

    internal static Map Of(IReadOnlyList<SourceType> types, Binder binder) {
        var bound = new Dictionary<SourceType, Bound>();
        foreach (var type in types) {
            if (binder.Bind(type) is { } found) {
                bound[type] = found;
            }
        }
        var groups = binder.Follow(types, bound);
        var instances = types.Where(bound.ContainsKey)
            .Select(t => new Instance(t.Ref, bound[t].Part, bound[t].Path, binder.FilesOf(t))).ToList();
        var helpers = types.Where(t => bound.TryGetValue(t, out var b) && b.FollowsUser).Select(t => t.Ref);
        return new Map(instances, helpers, groups, binder.Conflicts);
    }
}
