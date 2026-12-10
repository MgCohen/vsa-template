namespace EngineCore.Tests;

using Umpire.Architecture;

static class TestTypes {
    public static SourceType Of(string fullName, string assembly, string file) =>
        new(new ArchType(new TypeRef(fullName, assembly), TagsOf([]), []), [file]);

    public static SourceType Tagged(this SourceType type, params TypeTag[] tags) =>
        type with { Type = type.Type with { Tags = TagsOf(tags) } };

    public static SourceType Linked(this SourceType type, RelationKind kind, string target, params string[] arguments) =>
        type with {
            Type = type.Type with {
                Relations = [.. type.Type.Relations, new Relation(kind, RefIn(type, target), [.. arguments.Select(a => RefIn(type, a))])],
            },
        };

    public static SourceType Mentioning(this SourceType user, SourceType helper) =>
        user.Linked(RelationKind.Mention, helper.Ref.FullName);

    public static SourceType Nested(this SourceType type) =>
        type with { Type = type.Type with { Ref = type.Ref with { FullName = $"{type.Ref.Namespace}.Outer+{type.Ref.Name}" } }, IsNested = true };

    static TypeRef RefIn(SourceType type, string fullName) => new(fullName, type.Ref.Assembly);

    static IReadOnlyTagSet<TypeTag> TagsOf(TypeTag[] tags) {
        var set = new TagSet<TypeTag>();
        if (!tags.OfType<TypeTag.Kind>().Any()) {
            set.Add(TypeTag.Kind.Class);
        }
        foreach (var tag in tags) {
            set.Add(tag);
        }
        return set.ToReadOnly();
    }
}
