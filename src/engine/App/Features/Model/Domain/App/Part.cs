namespace Umpire.CheckModel;

public sealed class Part {
    readonly DataPart row;
    readonly HashSet<string> bases;
    readonly List<Part> children = [];

    internal Part(
        DataPart row,
        Part? parent,
        TypeName concept,
        IEnumerable<string> bases,
        IReadOnlyList<TypeName> types,
        TypeName? takenBy) {
        this.row = row;
        this.bases = new HashSet<string>(bases, StringComparer.Ordinal) { concept.FullName };
        Parent = parent;
        Concept = concept;
        Types = types;
        TakenBy = takenBy;
        Path = PathOf(row, concept, parent);
        Ancestry = [this, .. parent?.Ancestry ?? []];
        Groups = [.. Ancestry.Where(p => p.IsGroup)];
        parent?.children.Add(this);
    }

    public string Id => row.Id;
    public Part? Parent { get; }
    public IReadOnlyList<Part> Ancestry { get; }
    public IReadOnlyList<Part> Groups { get; }
    public TypeName Concept { get; }
    public string Name => Concept.Display;
    public string Path { get; }
    public string Folder => row.Folder ?? "";
    public bool HasFolder => row.Folder is not null;
    public bool IsGroup => row.Tags.Has<DataTag.Group>();
    public bool IsBlockPlace => row.Tags.Has<DataTag.BlockPlace>();
    public bool IsKernelRoot => row.Tags.Has<DataTag.KernelRoot>();
    public bool IsApp => Is(Parts.AppConcept);
    public string? External => row.Type == DataPart.External ? row.Assembly : null;
    public bool IsExternal => External is not null;
    public IReadOnlyList<TypeName> Types { get; }
    public TypeName? TakenBy { get; }
    public bool IsInParentFolder => !HasFolder && !IsGroup;
    public IReadOnlyList<Part> InThisFolder =>
        [.. children.Where(c => c.IsInParentFolder).SelectMany(c => new[] { c }.Concat(c.InThisFolder))];

    public bool Is(string concept) => bases.Contains(concept);

    public bool IsUnder(string concept) => Ancestry.Any(p => p.Is(concept));

    public override string ToString() => Name;

    static string PathOf(DataPart row, TypeName concept, Part? parent) {
        var own = row.Tags.Has<DataTag.Group>() ? $"{row.Folder}/{{{concept.Display.ToLowerInvariant()}}}" : row.Folder;
        if (parent is null || own is null) {
            return own ?? parent?.Path ?? "";
        }
        return parent.Path.Length == 0 ? own : $"{parent.Path}/{own}";
    }
}
