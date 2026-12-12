namespace CheckModel.Tests;

using Umpire.Architecture;
using Umpire.CheckModel;

[Parallelizable(ParallelScope.Self)]
public sealed class RelationTextTests {
    const string Project = "Sample";

    static readonly TypeRef note = new("Sample.Note", Project);
    static readonly TypeRef text = new("System.String", "netstandard");
    static readonly TypeRef flag = new("System.Boolean", "netstandard");
    static readonly TypeRef handler = new("Kit.IHandler`1", "Kit");

    [Test]
    public void A_type_of_the_own_assembly_has_no_assembly_name() =>
        Assert.Multiple(() => {
            Assert.That(RelationText.RefText(note, Project), Is.EqualTo("Sample.Note"));
            Assert.That(RelationText.RefText(text, Project), Is.EqualTo("System.String@netstandard"));
            Assert.That(RelationText.RefOf("Sample.Note", Project), Is.EqualTo(note));
            Assert.That(RelationText.RefOf("System.String@netstandard", Project), Is.EqualTo(text));
        });

    [Test]
    public void A_relation_with_type_arguments_is_one_text() {
        const string Line = "implements Kit.IHandler`1@Kit<Sample.Note>";
        var relation = new Relation(RelationKind.Implements, handler, [note]);

        Assert.Multiple(() => {
            Assert.That(RelationText.Write([relation], Project), Is.EqualTo(new[] { Line }));
            Assert.That(Texts(RelationText.Read(Line, Project)), Is.EqualTo(Texts([relation])));
        });
    }

    [Test]
    public void The_exposed_targets_of_one_member_are_one_line() {
        var relations = new[] {
            new Relation(RelationKind.Expose, flag, [], Access.Public, "Of(System.String)"),
            new Relation(RelationKind.Expose, text, [], Access.Public, "Of(System.String)"),
            new Relation(RelationKind.Expose, text, [], Access.Internal, "Name"),
        };

        var lines = RelationText.Write(relations, Project);

        Assert.Multiple(() => {
            Assert.That(lines, Is.EqualTo(new[] {
                "expose:public:'Of(System.String)' System.Boolean@netstandard System.String@netstandard",
                "expose:internal:'Name' System.String@netstandard",
            }));
            var read = lines.SelectMany(line => RelationText.Read(line, Project));
            Assert.That(Texts(read), Is.EqualTo(Texts(relations)));
        });
    }

    [Test]
    public void A_member_with_a_quote_and_a_space_reads_back() {
        var relation = new Relation(RelationKind.MemberAttribute, note, [], Member: "it's a (x)");

        var line = RelationText.Write([relation], Project).Single();

        Assert.Multiple(() => {
            Assert.That(line, Is.EqualTo("memberAttribute:'it\\'s a (x)' Sample.Note"));
            Assert.That(Texts(RelationText.Read(line, Project)), Is.EqualTo(Texts([relation])));
        });
    }

    [TestCase("use")]
    [TestCase("base Sample.A Sample.B")]
    [TestCase("used Sample.A")]
    [TestCase("expose:open:'M' Sample.A")]
    [TestCase("use Kit.List`1<Sample.A")]
    [TestCase("use @Kit")]
    [TestCase("mention Sample.A")]
    public void A_relation_text_that_is_not_valid_fails(string line) =>
        Assert.That(() => RelationText.Read(line, Project), Throws.TypeOf<FormatException>());

    [Test]
    public void A_relation_of_a_kind_that_the_facts_file_does_not_have_is_not_written() =>
        Assert.That(() => RelationText.Write([new Relation(RelationKind.Mention, new TypeRef("Sample.A", Project), [])], Project),
            Throws.ArgumentException.With.Message.Contains("Mention"));

    static IEnumerable<string> Texts(IEnumerable<Relation> relations) =>
        relations.Select(r => $"{r.Kind} {r.Target} <{string.Join(",", r.Args)}> {r.Access} {r.Member}");
}
