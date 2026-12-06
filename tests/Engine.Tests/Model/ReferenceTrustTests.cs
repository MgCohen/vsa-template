namespace CheckModel.Tests;

using Umpire.CheckModel;

public sealed class ReferenceTrustTests {
    const string Store = "namespace Sample;\npublic class Store : Base;\n";

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_changed_method_body_of_the_reference_does_not_lower_the_finding() {
        using var build = Built();

        build.Write("Ui/Base.cs", "namespace Sample;\n\npublic class Base { public int Run() { return 2; } }\n");
        build.Analyze(build.Compile("Ui", "Ui/Base.cs"));

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Error));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [TestCase("private int Hidden() => 2;")]
    [TestCase("internal int Hidden() => 2;")]
    public void A_member_that_a_dependent_project_does_not_see_does_not_lower_the_finding(string member) {
        using var build = Built();

        build.Write("Ui/Base.cs", $"namespace Sample;\npublic class Base {{ public int Run() {{ return 1; }} {member} }}\n");
        build.Analyze(build.Compile("Ui", "Ui/Base.cs"));

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Error));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_new_file_of_a_nested_project_is_not_hidden_by_a_compile_of_the_root() {
        using var build = new SampleBuild("Root", "Data");
        build.Save(Definition);
        build.Options["build_property.ProjectDir"] = build.Block;
        build.Write("Ui/Base.cs", "namespace Sample;\npublic class Base;\n");
        build.Write("Data/Data.csproj", "");
        build.Write("Data/Store.cs", Store);
        var root = build.Compile("Root", "Ui/Base.cs");
        build.Analyze(root);
        build.Options["build_property.ProjectDir"] = Path.Combine(build.Block, "Data");
        build.Analyze(build.Compile("Data", [root], "Data/Store.cs"));
        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Error));

        build.Write("Data/Store.Part.cs", "namespace Sample;\npublic partial class Store;\n");
        build.Options["build_property.ProjectDir"] = build.Block;
        build.Analyze(root);

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Warning));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_new_file_of_a_nested_project_with_no_facts_file_does_not_lower_a_finding() {
        using var build = new SampleBuild("Ui", "Data");
        build.Options["build_property.ProjectDir"] = build.Block;
        build.Write("Tests/Tests.csproj", "");
        build.Write("Tests/First.cs", "class First;");
        build.Write("Tests/Shared.cs", "namespace Sample;\npublic class Shared;\n");
        Fill(build);
        build.Analyze(build.Compile("Ui", "Ui/Base.cs", "Tests/Shared.cs"));
        build.Analyze(build.Compile("Data", [build.Compile("Ui", "Ui/Base.cs", "Tests/Shared.cs")], "Data/Store.cs"));

        build.Write("Tests/Second.cs", "class Second;");

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Error));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_file_with_an_old_time_that_moves_into_the_project_lowers_the_finding() {
        using var build = new SampleBuild("Ui", "Data");
        build.Write("Data/Store.Part.txt", "namespace Sample;\npublic partial class Store;\n");
        Fill(build);

        File.Move(Path.Combine(build.Block, "Data", "Store.Part.txt"), Path.Combine(build.Block, "Data", "Store.Part.cs"));

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Warning));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_new_file_lowers_the_finding_of_a_saved_type() {
        using var build = Built();

        build.Write("Data/Store.Part.cs", "namespace Sample;\npublic partial class Store;\n");

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Warning));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void An_older_file_that_no_project_compiles_does_not_lower_a_finding() {
        using var build = new SampleBuild("Ui", "Data");
        build.Write("Data/Excluded.cs", "class Excluded;");

        Fill(build);

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Error));
    }

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_generated_base_with_no_file_does_not_lower_the_finding() {
        using var build = new SampleBuild("Data");
        build.Save(Definition);
        build.Write("Data/Store.cs", Store);
        build.Write("obj/Base.cs", "namespace Sample;\npublic class Base;\n");

        build.Analyze(build.Compile("Data", "Data/Store.cs", "obj/Base.cs"));

        Assert.That(WrongTrait(build), Is.EqualTo(Severity.Error));
    }

    static Definition Definition => Samples.Layers with {
        Traits = [new TraitRule([Samples.Entry(Samples.Data)], [1], new Trait(TraitKind.Static, []))],
        Uses = [new UseRule(false, [Samples.Entry(Samples.Data)], Permission.Allow, [Samples.Entry(Samples.Ui)],
            [new UsePair(1, 0, Access.Public, [], [])])],
    };

    static SampleBuild Built() {
        var build = new SampleBuild("Ui", "Data");
        Fill(build);
        return build;
    }

    static void Fill(SampleBuild build) {
        build.Save(Definition);
        build.Write("Ui/Base.cs", "namespace Sample;\npublic class Base { public int Run() { return 1; } }\n");
        build.Write("Data/Store.cs", Store);
        var ui = build.Compile("Ui", "Ui/Base.cs");
        build.Analyze(ui);
        build.Analyze(build.Compile("Data", [ui], "Data/Store.cs"));
    }

    static Severity WrongTrait(SampleBuild build) =>
        build.Check().Findings.Single(f => f.Code == RuleCodes.WrongTrait).Severity;
}
