namespace Umpire.CheckModel;

public sealed class Map {
    readonly Func<TypeName, Placement?> placementOf;

    public Map(IReadOnlyList<TypeBinding> bindings, Func<TypeName, Placement?> placementOf) {
        Bindings = bindings;
        this.placementOf = placementOf;
    }

    public IReadOnlyList<TypeBinding> Bindings { get; }

    public IReadOnlyList<Instance> Instances => [.. Bindings
        .Select(b => placementOf(b.Type) is { } placement ? new Instance(placement.Part, placement.Values, placement.Path) : null)
        .OfType<Instance>()
        .GroupBy(i => new InstanceKey(i.Part, i.Path))
        .Select(g => g.First())];

    public IReadOnlyList<Instance> GroupInstances => [.. Instances
        .SelectMany(i => i.Part.Groups.Where(p => i.Values.ContainsKey(p.Name))
            .Select(group => new Instance(group, ValuesOf(group, i.Values), PathOf(group, i.Values))))
        .GroupBy(i => new InstanceKey(i.Part, i.Path))
        .Select(g => g.First())];

    static Dictionary<string, string> ValuesOf(Part group, IReadOnlyDictionary<string, string> values) =>
        group.Groups.Where(p => values.ContainsKey(p.Name)).ToDictionary(p => p.Name, p => values[p.Name]);

    static string PathOf(Part group, IReadOnlyDictionary<string, string> values) =>
        values.Aggregate(group.Path, (path, value) => path.Replace($"{{{value.Key.ToLowerInvariant()}}}", value.Value));
}
