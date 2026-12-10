namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class MergedChainsTests {
    static readonly TypeName Concept = new("Sample.Layer", "First");

    [Test]
    public void A_given_chain_wins_over_the_merged_types() {
        var chains = Chains([Facts("First", "Sample.Old")], new SelfChains());

        Assert.That(chains.BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer" }));
    }

    [Test]
    public void With_no_given_chain_the_merged_types_give_the_chain() {
        var chains = Chains([Facts("First", "Sample.Base")], null);

        Assert.That(chains.BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
    }

    [Test]
    public void Two_facts_files_with_one_full_name_give_the_chain_of_the_assembly_in_each_order() {
        var facts = new[] { Facts("Second", "Sample.Other"), Facts("First", "Sample.Base") };

        Assert.Multiple(() => {
            Assert.That(Chains(facts, null).BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
            Assert.That(Chains([.. facts.Reverse()], null).BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
        });
    }

    [Test]
    public void A_name_with_no_assembly_gives_the_chain_of_the_first_assembly_by_name_in_each_order() {
        var facts = new[] { Facts("Second", "Sample.Other"), Facts("First", "Sample.Base") };
        var name = Concept with { Assembly = "" };

        Assert.Multiple(() => {
            Assert.That(Chains(facts, null).BasesOf(name), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
            Assert.That(Chains([.. facts.Reverse()], null).BasesOf(name), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
        });
    }

    [Test]
    public void A_library_type_with_no_path_gives_no_chain() {
        var library = ProjectFacts.Of("First", [], [new FactsEntry(new Umpire.Architecture.TypeRef(Concept.FullName, "First"), true, [], FactsTags.None,
            [new Umpire.Architecture.Relation(Umpire.Architecture.RelationKind.Base, new Umpire.Architecture.TypeRef("Sample.Base", "First"), [])])]);

        Assert.That(new MergedChains([], _ => library, null).BasesOf(Concept), Is.Null);
    }

    static MergedChains Chains(IReadOnlyList<ProjectFacts> facts, IConceptChains? given) =>
        new(TypeMerge.Of(facts.Select(s => LoadedFacts.Of(".", s)), null).Types, _ => null, given);

    static ProjectFacts Facts(string assembly, string baseName) {
        var name = Concept with { Assembly = assembly };
        var type = new TypeFacts(name, new TypeLocation("Sample", 1, 1), new TypeContent(
            TypeKind.Class, MemberAccess.Public, false, false, false, false, false, false, false, [], [], [], [name, new TypeName(baseName, assembly)],
            [], [], [], []), []);
        return FactsRows.Of(assembly, [new CompiledFile(assembly + "/Layer.cs", false, [type])]);
    }
}
