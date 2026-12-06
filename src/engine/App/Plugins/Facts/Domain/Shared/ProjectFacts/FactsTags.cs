namespace Umpire.CheckModel;

using Umpire.Architecture;

public static class FactsTags {
    public static IReadOnlyTagSet<TypeTag> None { get; } = new TagSet<TypeTag>().ToReadOnly();

    public static IReadOnlyTagSet<TypeTag> Of(TypeContent content) {
        var tags = new TagSet<TypeTag>().Add(KindOf(content.Kind)).Add(VisibilityOf(content.Access));
        AddIf(tags, content.IsAbstract, new TypeTag.Abstract());
        AddIf(tags, content.IsStatic, new TypeTag.Static());
        AddIf(tags, content.IsSealed, new TypeTag.Sealed());
        AddIf(tags, content.IsRecord, new TypeTag.Record());
        AddIf(tags, content.IsPartial, new TypeTag.Partial());
        AddIf(tags, content.IsReadOnly, new TypeTag.ReadOnly());
        AddIf(tags, content.IsRefLike, new TypeTag.RefLike());
        AddIf(tags, content.MutableMembers.Count > 0, new TypeTag.Mutable([.. content.MutableMembers.Distinct(StringComparer.Ordinal)]));
        return tags.ToReadOnly();
    }

    public static TypeTag.Kind KindOf(TypeKind kind) => kind switch {
        TypeKind.Struct => TypeTag.Kind.Struct,
        TypeKind.Interface => TypeTag.Kind.Interface,
        TypeKind.Enum => TypeTag.Kind.Enum,
        TypeKind.Delegate => TypeTag.Kind.Delegate,
        _ => TypeTag.Kind.Class,
    };

    public static TypeTag.Visibility VisibilityOf(MemberAccess access) => access switch {
        MemberAccess.Private => TypeTag.Visibility.Private,
        MemberAccess.PrivateProtected => TypeTag.Visibility.PrivateProtected,
        MemberAccess.Protected => TypeTag.Visibility.Protected,
        MemberAccess.Internal => TypeTag.Visibility.Internal,
        MemberAccess.ProtectedInternal => TypeTag.Visibility.ProtectedInternal,
        _ => TypeTag.Visibility.Public,
    };

    public static TypeKind KindIn(IReadOnlyTagSet<TypeTag> tags) =>
        Enum.GetValues(typeof(TypeKind)).Cast<TypeKind>().FirstOrDefault(kind => tags.Has(KindOf(kind)));

    public static MemberAccess AccessIn(IReadOnlyTagSet<TypeTag> tags) =>
        Enum.GetValues(typeof(MemberAccess)).Cast<MemberAccess>().Where(access => tags.Has(VisibilityOf(access)))
            .DefaultIfEmpty(MemberAccess.Public).First();

    public static IReadOnlyList<string> MutableIn(IReadOnlyTagSet<TypeTag> tags) => tags.Find<TypeTag.Mutable>()?.Members ?? [];

    static void AddIf(TagSet<TypeTag> tags, bool condition, TypeTag tag) {
        if (condition) {
            tags.Add(tag);
        }
    }
}
