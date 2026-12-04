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
    public void Two_snapshots_with_one_full_name_give_the_chain_of_the_assembly_in_each_order() {
        var snapshots = new[] { Facts("Second", "Sample.Other"), Facts("First", "Sample.Base") };

        Assert.Multiple(() => {
            Assert.That(Chains(snapshots, null).BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
            Assert.That(Chains([.. snapshots.Reverse()], null).BasesOf(Concept), Is.EqualTo(new[] { "Sample.Layer", "Sample.Base" }));
        });
    }

    static MergedChains Chains(IReadOnlyList<Snapshot> snapshots, IConceptChains? given) =>
        new(TypeMerge.Of(snapshots.Select(s => LoadedSnapshot.Of(".", s)), null).Types, _ => null, given);

    static Snapshot Facts(string assembly, string baseName) {
        var name = Concept with { Assembly = assembly };
        var type = new TypeFacts(name, new TypeLocation("Sample", 1, 1), new TypeContent(
            TypeKind.Class, MemberAccess.Public, false, false, false, false, false, false, false, [], [], [], [name, new TypeName(baseName, assembly)],
            [], [], [], []), []);
        return Snapshot.Of(assembly, [new FileFacts(assembly + "/Layer.cs", false, [type])]);
    }
}
