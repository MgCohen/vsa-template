namespace Umpire.CheckModel;

using Api = Umpire.Architecture;

sealed class DataNode {
    readonly HashSet<string> bases;
    readonly List<DataNode> children = [];

    public DataNode(DataPart row, int position, DataNode? parent, TypeName concept, IEnumerable<string> bases, Api.PartOptions options) {
        Row = row;
        Position = position;
        Parent = parent;
        Concept = concept;
        Options = options;
        this.bases = new HashSet<string>(bases, StringComparer.Ordinal) { concept.FullName };
        parent?.children.Add(this);
        Groups = [.. SelfAndAncestors().Where(p => p.IsGroup)];
    }

    public DataPart Row { get; }
    public int Position { get; }
    public DataNode? Parent { get; }
    public TypeName Concept { get; }
    public Api.PartOptions Options { get; }
    public IReadOnlyList<DataNode> Children => children;
    public IReadOnlyList<DataNode> Groups { get; }
    public bool IsGroup => Row.Has(PartTag.Group);
    public bool IsExternal => Row.Type == DataPart.External;

    public bool Is(TypeName concept) => bases.Contains(concept.FullName);

    public bool InFamily(TypeName concept) =>
        Concept.FullName == concept.FullName || Concept.FullName.StartsWith(concept.FullName + "+", StringComparison.Ordinal);

    public bool Under(TypeName concept) => SelfAndAncestors().Any(a => a.Is(concept));

    public bool Holds(DataNode other) => other.SelfAndAncestors().Contains(this);

    public IEnumerable<DataNode> Walk() => new[] { this }.Concat(children.SelectMany(c => c.Walk()));

    public IEnumerable<DataNode> SelfAndAncestors() => new[] { this }.Concat(Ancestors());

    public IEnumerable<DataNode> Ancestors() {
        for (var p = Parent; p is not null; p = p.Parent) {
            yield return p;
        }
    }
}
