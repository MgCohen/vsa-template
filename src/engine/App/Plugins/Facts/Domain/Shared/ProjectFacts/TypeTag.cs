namespace Umpire.CheckModel;

public sealed record TypeTag(string Type) : ITypeTag {
    public static readonly IReadOnlyList<string> Words = [
        .. Enum.GetValues(typeof(TypeKind)).Cast<TypeKind>().Select(FactsTags.KindOf),
        .. Enum.GetValues(typeof(MemberAccess)).Cast<MemberAccess>().Select(FactsTags.AccessOf),
        FactsTags.Abstract, FactsTags.Static, FactsTags.Sealed, FactsTags.Record, FactsTags.Partial, FactsTags.ReadOnly, FactsTags.RefLike,
    ];
}
