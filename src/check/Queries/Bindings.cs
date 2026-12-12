namespace Umpire.Architecture;

public sealed class Bindings {
    readonly Dictionary<string, Binding> byName;

    public Bindings(IReadOnlyList<Binding> all, IReadOnlyList<UnmappedType> unmapped, Lineage lineage) {
        All = all;
        Unmapped = unmapped;
        Lineage = lineage;
        byName = all.ToDictionary(b => b.Type.Ref.FullName);
    }

    public IReadOnlyList<Binding> All { get; }
    public IReadOnlyList<UnmappedType> Unmapped { get; }
    public Lineage Lineage { get; }
    public IReadOnlyList<SourceType> BoundTypes => [.. All.Where(b => !b.External).Select(b => b.Type)];
    public IReadOnlyList<SourceType> AppTypes => [.. BoundTypes.Concat(Unmapped.Select(u => u.Type))];

    public Binding? Of(string fullName) => byName.TryGetValue(fullName, out var binding) ? binding : null;
}
