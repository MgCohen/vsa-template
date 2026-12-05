namespace Umpire.CheckModel;

public sealed class Subjects {
    readonly HashSet<Part> set;
    readonly HashSet<string> plain;
    readonly Map map;

    internal Subjects(IReadOnlyList<SubjectEntry> entries, Map map) {
        Entries = entries;
        Parts = [.. entries.SelectMany(entry => entry.Parts).Distinct()];
        Types = [.. entries.SelectMany(entry => entry.Types).Distinct()];
        this.map = map;
        set = [.. Parts];
        plain = new HashSet<string>(Types.Select(type => type.FullName), StringComparer.Ordinal);
    }

    public IReadOnlyList<SubjectEntry> Entries { get; }
    public IReadOnlyList<Part> Parts { get; }
    public IReadOnlyList<TypeName> Types { get; }
    public IEnumerable<TypeBinding> Bindings => map.Bindings.Where(Holds);
    public IEnumerable<Instance> Instances => map.Instances.Where(instance => set.Contains(instance.Part));

    public bool Holds(Part part) => set.Contains(part);

    public bool Holds(TypeBinding binding) => set.Contains(binding.Part) || plain.Contains(binding.Type.FullName);
}
