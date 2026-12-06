namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record FactsEntry(
    TypeRef Ref, bool Local, IReadOnlyList<string> Paths, IReadOnlyTagSet<TypeTag> Tags, IReadOnlyList<Relation> Relations) {
    public TypeName TypeName => new(Ref.FullName, Ref.Assembly);

    public ArchType Type => new(Ref, Tags, Relations);
}
