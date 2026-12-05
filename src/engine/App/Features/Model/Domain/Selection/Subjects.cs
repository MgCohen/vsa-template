namespace Umpire.CheckModel;

public sealed class Subjects {
    readonly HashSet<Part> set;
    readonly HashSet<string> plain;
    readonly Map map;

    internal Subjects(IReadOnlyList<Part> parts, IReadOnlyList<TypeName> types, IReadOnlyList<IPairFilter> pairFilters, Map map) {
        Parts = parts;
        Types = types;
        PairFilters = pairFilters;
        this.map = map;
        set = [.. parts];
        plain = new HashSet<string>(types.Select(type => type.FullName), StringComparer.Ordinal);
    }

    public IReadOnlyList<Part> Parts { get; }
    public IReadOnlyList<TypeName> Types { get; }
    public IReadOnlyList<IPairFilter> PairFilters { get; }
    public IEnumerable<TypeBinding> Bindings => map.Bindings.Where(Holds);
    public IEnumerable<Instance> Instances => map.Instances.Where(instance => set.Contains(instance.Part));

    public bool Holds(Part part) => set.Contains(part);

    public bool Holds(TypeBinding binding) => set.Contains(binding.Part) || plain.Contains(binding.Type.FullName);
}
