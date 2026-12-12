namespace Engine.Tests;

using System.Text.Json;
using Facts.Infrastructure.Json;
using Umpire.Architecture;

[Parallelizable(ParallelScope.Self)]
public sealed class ArchTypeJsonTests {
    static readonly TypeRef screen = new("Sample.Ui.Screen", "Sample");
    static readonly TypeRef store = new("Sample.Data.Store+Entry", "Sample");

    [Test]
    public void The_type_tags_have_their_tag_names() {
        var tags = TagTypes.Scan([typeof(TypeTag).Assembly]);

        Assert.That(
            new TypeTag[] {
                new TypeTag.Abstract(), new TypeTag.RefLike(), TypeTag.Kind.Class, TypeTag.Visibility.ProtectedInternal,
                new TypeTag.Mutable(["Count"]),
            }.Select(tags.Name),
            Is.EqualTo(new[] {
                "abstract", "ref-like", "kind:class", "visibility:protected-internal", "mutable:members:'Count'",
            }));
    }

    [Test]
    public void A_type_is_the_same_after_a_round_trip() {
        var type = new ArchType(
            screen,
            new TagSet<TypeTag>().Add(TypeTag.Kind.Class).Add(TypeTag.Visibility.Public).Add(new TypeTag.Sealed())
                .ToReadOnly(),
            [
                new Relation(RelationKind.Base, store, [screen]),
                new Relation(RelationKind.Expose, store, [], Access.Internal, "Load"),
            ]);

        var text = JsonFiles.Default.Write(type);
        var read = JsonFiles.Default.Read<ArchType>(text)!;

        Assert.Multiple(() => {
            Assert.That(text, Does.Contain("\"ref\": \"Sample.Ui.Screen, Sample\""));
            Assert.That(text, Does.Contain("\"target\": \"Sample.Data.Store+Entry, Sample\""));
            Assert.That(text, Does.Contain("\"kind:class\"").And.Contain("\"Expose\""));
            Assert.That(read.Ref, Is.EqualTo(screen));
            Assert.That(read.Tags.Has(TypeTag.Kind.Class) && read.Tags.Has<TypeTag.Sealed>(), Is.True);
            Assert.That(read.Relations, Is.EqualTo(type.Relations).Using<Relation>(Same));
            Assert.That(JsonFiles.Default.Write(read), Is.EqualTo(text));
        });
    }

    [Test]
    public void A_tag_of_another_family_is_an_error() {
        var files = new JsonFiles(JsonFiles.ConvertersOf(TagTypes.Scan([typeof(TypeTag).Assembly, typeof(OtherTag).Assembly])));

        Assert.Multiple(() => {
            Assert.That(files.Read<ITag>("\"gate\""), Is.TypeOf<OtherTag.Gate>());
            Assert.Throws<JsonException>(() => files.Read<ArchType>("{\"ref\":\"A, B\",\"tags\":[\"gate\"],\"relations\":[]}"));
        });
    }

    [Test]
    public void A_tag_that_does_not_exist_is_an_error() =>
        Assert.Throws<JsonException>(() => JsonFiles.Default.Read<ArchType>(
            "{\"ref\":\"A, B\",\"tags\":[\"no-such-tag\"],\"relations\":[]}"));

    public abstract record OtherTag : Tag {
        public sealed record Gate : OtherTag;
    }

    static bool Same(Relation a, Relation b) =>
        a.Kind == b.Kind && a.Target == b.Target && a.Args.SequenceEqual(b.Args)
        && a.Access == b.Access && a.Member == b.Member;
}
