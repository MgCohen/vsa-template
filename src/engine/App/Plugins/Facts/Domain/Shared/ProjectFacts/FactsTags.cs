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

    public static IReadOnlyList<ITypeTag> Of(TypeContent content) => [
        .. new[] {
            KindOf(content.Kind),
            AccessOf(content.Access),
            content.IsAbstract ? Abstract : "",
            content.IsStatic ? Static : "",
            content.IsSealed ? Sealed : "",
            content.IsRecord ? Record : "",
            content.IsPartial ? Partial : "",
            content.IsReadOnly ? ReadOnly : "",
            content.IsRefLike ? RefLike : "",
        }.Where(tag => tag.Length > 0).Select(tag => new TypeTag(tag)),
        .. content.MutableMembers.Count > 0
            ? new ITypeTag[] { MutableTag.Of([.. content.MutableMembers.Distinct(StringComparer.Ordinal)]) }
            : [],
    ];

    public static bool Has(IReadOnlyList<ITypeTag> tags, string word) => tags.Any(tag => tag.Type == word);

    public static IReadOnlyList<string> MutableIn(IReadOnlyList<ITypeTag> tags) => tags.OfType<MutableTag>().FirstOrDefault()?.Members ?? [];

    public static string KindOf(TypeKind kind) => kind.ToString().ToLowerInvariant();

    public static string AccessOf(MemberAccess access) => access switch {
        MemberAccess.ProtectedInternal => "protected-internal",
        MemberAccess.PrivateProtected => "private-protected",
        _ => access.ToString().ToLowerInvariant(),
    };

    public static TypeKind KindIn(IReadOnlyList<ITypeTag> tags) =>
        Enum.GetValues(typeof(TypeKind)).Cast<TypeKind>().FirstOrDefault(kind => Has(tags, KindOf(kind)));

    public static MemberAccess AccessIn(IReadOnlyList<ITypeTag> tags) =>
        Enum.GetValues(typeof(MemberAccess)).Cast<MemberAccess>().Where(access => Has(tags, AccessOf(access)))
            .DefaultIfEmpty(MemberAccess.Public).First();
}
