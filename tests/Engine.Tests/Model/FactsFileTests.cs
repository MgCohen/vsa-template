namespace CheckModel.Tests;

using System.Text;
using System.Text.RegularExpressions;
using StateHelpers;
using Umpire.Architecture;
using Umpire.CheckModel;

public sealed class FactsFileTests {
    static readonly TypeName Base = new("Kit.Base`1", "Kit");
    static readonly TypeName Root = new("Kit.Root", "Kit");
    static readonly TypeName Handler = new("Kit.IHandler`1", "Kit");
    static readonly TypeName Note = new("Sample.Note", "Sample");
    static readonly TypeName Store = new("Sample.Store", "Sample");
    static readonly TypeName Object = new("System.Object", "netstandard");

    [Test]
    public void Two_writes_of_one_facts_file_give_the_same_bytes_with_lf_and_no_bom() {
        using var temp = new TempState();
        var file = temp.State.FactsFileOf("Sample");

        temp.State.Save(Sample());
        var first = File.ReadAllBytes(file);
        File.Delete(file);
        temp.State.Save(Sample());
        var second = File.ReadAllBytes(file);

        Assert.Multiple(() => {
            Assert.That(second, Is.EqualTo(first));
            Assert.That(first.Take(3), Is.Not.EqualTo(Encoding.UTF8.GetPreamble()));
            Assert.That(Encoding.UTF8.GetString(first), Does.Not.Contain("\r"));
        });
    }

    [Test]
    public void A_type_reference_is_a_type_name_with_its_assembly_and_only_the_file_has_an_id() {
        var text = StateText.Write(Sample());

        Assert.Multiple(() => {
            Assert.That(text.Split(["\"id\""], StringSplitOptions.None), Has.Length.EqualTo(2));
            Assert.That(text, Does.Contain("\"id\": {\"project\": \"Sample\"}"));
            Assert.That(text, Does.Contain("\"version\": 11"));
            Assert.That(Names(text), Is.EqualTo(new[] { "Kit.Base`1", "Kit.Root", "Sample.Store" }));
            Assert.That(text, Does.Contain("\"base Kit.Base`1@Kit<Sample.Note>\""));
        });
    }

    [Test]
    public void Each_key_is_on_its_own_line_and_each_relation_is_one_line() {
        var lines = StateText.Write(Sample()).Split('\n');

        Assert.Multiple(() => {
            Assert.That(lines, Does.Contain("      \"tags\": [\"kind:class\", \"visibility:public\", \"sealed\"],"));
            Assert.That(lines, Does.Contain("        \"base Kit.Base`1@Kit<Sample.Note>\","));
            var relations = lines.Where(line => Regex.IsMatch(line, "^        \"(base|implements|use) "));
            Assert.That(relations, Has.Exactly(5).Items);
            Assert.That(lines, Does.Contain("  \"references\": [\"Sample\", \"netstandard\"],"));
            Assert.That(lines, Has.None.Contains("\"local\""));
            Assert.That(lines, Has.None.Contains("\"notCompiled\""));
        });
    }

    [Test]
    public void A_read_gives_the_base_chain_the_interfaces_and_the_type_arguments_back() {
        var read = FactsText.Read(StateText.Write(Sample()));
        var store = read.Local.Single().Type;
        var direct = store.Relations.Single(r => r.Kind == RelationKind.Base);

        Assert.Multiple(() => {
            Assert.That(new Lineage(read.Types.Select(t => t.Type)).Of(store), Is.EqualTo(new[] { Store, Base, Root, Object, Handler }.Select(RefOf)));
            Assert.That(Lineage.BaseArgs(store).Distinct(), Is.EqualTo(new[] { RefOf(Note) }));
            Assert.That(store.Relations.Where(r => r.Kind == RelationKind.Implements).Select(r => r.Target), Is.EqualTo(new[] { RefOf(Handler) }));
            Assert.That(new[] { direct.Target }.Concat(direct.Args), Is.EqualTo(new[] { Base, Note }.Select(RefOf)));
            Assert.That(store.Tags.Has<TypeTag.Sealed>(), Is.True);
        });
    }

    [Test]
    public void An_outside_type_with_no_relation_is_only_its_assembly_and_reads_as_a_reference() {
        var read = FactsText.Read(StateText.Write(Sample()));

        Assert.That(read.References.Select(r => r.Name), Is.EqualTo(new[] { "Kit", "Sample", "netstandard" }));
    }

    [Test]
    public void A_type_with_no_file_is_a_local_entry_with_no_path_and_reads_as_unplaced() {
        var read = FactsText.Read(StateText.Write(Sample([new UnplacedType("Sample.Hidden")])));

        Assert.That(read.Unplaced.Select(u => u.Ref.FullName), Is.EqualTo(new[] { "Sample.Hidden" }));
    }

    [Test]
    public void A_compiler_made_type_and_its_relations_are_not_in_the_facts_file() {
        var generated = Samples.Type("<RegexGenerator_g>F00__Version_1", Samples.Use("Note", 4));
        var user = Samples.Type("Parser", Samples.Use("<RegexGenerator_g>F00__Version_1", 5));
        var facts = FactsRows.Of(
            "Sample", [Samples.File("Data/Parser.cs", user), Samples.File("Data/Regex.g.cs", generated)],
            [new UnplacedType("Sample.<RegexGenerator_g>F00__Version_1+Runner")]);

        var text = StateText.Write(facts);

        Assert.Multiple(() => {
            Assert.That(text, Does.Not.Contain("<"));
            Assert.That(Names(text), Does.Contain("Sample.Parser"));
        });
    }

    static ProjectFacts Sample(IReadOnlyList<UnplacedType>? unplaced = null) {
        var content = new TypeContent(
            TypeKind.Class, MemberAccess.Public, false, false, true, false, false, false, false, [],
            [new TypeShape("Kit.IHandler`1<Sample.Note>", [Handler, Note])], [new TypeShape("Kit.IHandler`1<Sample.Note>", [Handler, Note])],
            [Store, Base, Root, Object, Handler], [Note], [], [], [], new TypeShape("Kit.Base`1<Sample.Note>", [Base, Note]));
        var store = new TypeFacts(Store, new TypeLocation("Sample", 3, 14), content, []);
        return FactsRows.Of("Sample", [Samples.File("Data/Store.cs", store)], unplaced);
    }

    static TypeRef RefOf(TypeName name) => new(name.FullName, name.Assembly);

    static IEnumerable<string> Names(string text) => text.Split('\n')
        .Where(line => line.TrimStart().StartsWith("\"ref\": ", StringComparison.Ordinal))
        .Select(line => line.Trim().Substring("\"ref\": \"".Length).Split('"', '@')[0]);
}
