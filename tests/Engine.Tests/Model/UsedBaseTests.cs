namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class UsedBaseTests {
    static readonly TypeName shared = Samples.Concept("Shared");

    [TestCase("Alpha")]
    [TestCase("Zeta")]
    public void A_project_that_only_uses_a_base_type_does_not_cut_the_chain_of_bases(string user) {
        using var build = new SampleBuild();
        var part = Samples.Part(shared, "") with { Folder = null, Types = [new TypeName("Sample.RootBase", "Lib")] };
        build.Save(Samples.Layers with {
            Parts = [Samples.Layers.Parts[0], Samples.Part(Samples.Data, "Data", part)],
            Uses = [],
            Traits = [new TraitRule([Samples.Entry(shared)], [2], TagTrait.Of<Umpire.Architecture.TypeTag.Static>())],
        });
        build.Write("Data/Base.cs",
            "namespace Sample;\npublic class RootBase;\npublic class MidBase : RootBase;\npublic class Leaf : MidBase;\n");
        build.Write("Ui/UserType.cs", "namespace Sample;\npublic class UserType {\n    public MidBase M = null!;\n}\n");
        var lib = build.Compile("Lib", "Data/Base.cs");
        build.Analyze(lib);
        build.Analyze(build.Compile(user, [lib], "Ui/UserType.cs"));

        var report = build.Check();

        Assert.That(report.Findings.Where(f => f.Code == RuleCodes.WrongTrait).Select(f => f.Type?.Name),
            Is.EquivalentTo(new[] { "RootBase", "MidBase", "Leaf" }));
    }
}
