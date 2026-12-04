namespace CheckModel.Tests;

using System.Text.RegularExpressions;
using Umpire.CheckModel;

public sealed class FactsConceptChainsTests {
    static readonly TypeName Concept = new("Sample.Layer", "First");

    [Test]
    public void A_given_chain_wins_over_the_snapshots() {
        var chains = new FactsConceptChains(() => [Facts("First", "Sample.Old")], _ => null, new SelfChains());

        Assert.That(chains.BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer" }));
    }

    [Test]
    public void Two_snapshots_with_one_full_name_give_the_chain_of_the_assembly_in_each_order() {
        var snapshots = new[] { Facts("Second", "Sample.Other"), Facts("First", "Sample.Base") };

        Assert.Multiple(() => {
            Assert.That(new FactsConceptChains(() => snapshots, _ => null).BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
            Assert.That(new FactsConceptChains(() => snapshots.Reverse(), _ => null).BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
        });
    }

    [TestCase("\"concept\":1", "\"concept\":99", "type index 99")]
    [TestCase("\"path\":\"Ui\"", "\"path\":\"Missing:Ui\"", "parent path Missing")]
    public void A_bad_architecture_file_gives_a_format_error(string from, string to, string text) {
        var file = SampleData.Of(Samples.Layers).Write();
        Assert.That(file, Does.Contain(from));

        var error = Assert.Throws<FormatException>(() => DefinitionData.Read(new Regex(Regex.Escape(from)).Replace(file, to, 1)));

        Assert.That(error!.Message, Does.Contain(text));
    }

    static Snapshot Facts(string assembly, string baseName) {
        var name = Concept with { Assembly = assembly };
        var type = new TypeFacts(name, new TypeLocation("Sample", 1, 1), new TypeContent(
            TypeKind.Class, MemberAccess.Public, false, false, false, false, false, false, false, [], [], [], [name, new TypeName(baseName, assembly)],
            [], [], [], []), []);
        return Snapshot.Of(assembly, [new FileFacts(assembly + "/Layer.cs", "", 0, false, [type])]);
    }
}
