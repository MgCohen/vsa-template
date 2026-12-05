namespace Umpire.Architecture;

internal sealed class Entry(Type concept, UseTags tags) {
    public Type Target { get; } = concept;
    public UseTags Tags { get; } = tags;
    public Depth? Depth => Tags.Depth;
    public Access? Access => Tags.Access;
    public Boundary? Boundary => Tags.Boundary;
    public List<Filter> Filters { get; } = [];
    string Name => Concept.Display(Target) + (Tags.Items.Count > 0 ? $"({Tags})" : "");

    public override string ToString() => string.Join(" ", new[] { Name }.Concat(Filters.Select(f => f.ToString())));
}
