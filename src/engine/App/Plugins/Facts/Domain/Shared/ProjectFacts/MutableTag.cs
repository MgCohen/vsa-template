namespace Umpire.CheckModel;

public sealed record MutableTag(string Type, IReadOnlyList<string> Members) : ITypeTag {
    public static readonly IReadOnlyList<string> Words = [FactsTags.Mutable];

    public static MutableTag Of(IReadOnlyList<string> members) => new(FactsTags.Mutable, members);
}
