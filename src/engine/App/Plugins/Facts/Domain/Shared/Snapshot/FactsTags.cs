namespace Umpire.CheckModel;

public static class FactsTags {
    public const string Abstract = "abstract";
    public const string Static = "static";
    public const string Sealed = "sealed";
    public const string Record = "record";
    public const string Partial = "partial";
    public const string ReadOnly = "readonly";
    public const string RefLike = "ref";
    public const string Mutable = "mutable";

    public static IReadOnlyList<string> Of(TypeContent content) => [
        KindOf(content.Kind),
        AccessOf(content.Access),
        .. new[] {
            content.IsAbstract ? Abstract : "",
            content.IsStatic ? Static : "",
            content.IsSealed ? Sealed : "",
            content.IsRecord ? Record : "",
            content.IsPartial ? Partial : "",
            content.IsReadOnly ? ReadOnly : "",
            content.IsRefLike ? RefLike : "",
            content.MutableMembers.Count > 0 ? Mutable : "",
        }.Where(tag => tag.Length > 0),
    ];

    public static string KindOf(TypeKind kind) => kind.ToString().ToLowerInvariant();

    public static string AccessOf(MemberAccess access) => access switch {
        MemberAccess.ProtectedInternal => "protected-internal",
        MemberAccess.PrivateProtected => "private-protected",
        _ => access.ToString().ToLowerInvariant(),
    };

    public static TypeKind KindIn(IReadOnlyList<string> tags) =>
        Enum.GetValues(typeof(TypeKind)).Cast<TypeKind>().FirstOrDefault(kind => tags.Contains(KindOf(kind)));

    public static MemberAccess AccessIn(IReadOnlyList<string> tags) =>
        Enum.GetValues(typeof(MemberAccess)).Cast<MemberAccess>().Where(access => tags.Contains(AccessOf(access)))
            .DefaultIfEmpty(MemberAccess.Public).First();
}
