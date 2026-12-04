namespace Umpire.CheckModel;

public sealed record FactsEntry(
    bool Local, string Name, string Assembly, IReadOnlyList<string> Paths, IReadOnlyList<ITypeTag> Tags, IReadOnlyList<FactsRelation> Relations) {
    public TypeName TypeName => new(Name, Assembly);
}
