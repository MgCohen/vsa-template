namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class FactsTags {
    public static IReadOnlyTagSet<TypeTag> None { get; } = new TagSet<TypeTag>().ToReadOnly();
}
