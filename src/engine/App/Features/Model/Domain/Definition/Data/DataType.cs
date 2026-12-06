namespace Umpire.CheckModel;

using Umpire.Architecture;

public sealed record DataType(string Name, string Assembly, IReadOnlyTagSet<DataTag> Tags) {
    public TypeName TypeName => new(Name, Assembly);
}
