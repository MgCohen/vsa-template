namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record DataType(string Name, string Assembly, IReadOnlyTagSet<Tag> Tags) {
    public TypeName TypeName => new(Name, Assembly);
}
