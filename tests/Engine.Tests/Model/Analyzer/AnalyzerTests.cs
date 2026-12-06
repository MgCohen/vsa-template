namespace CheckModel.Tests;

using Microsoft.CodeAnalysis;
using Umpire.CheckModel;

public sealed class AnalyzerTests {
    const string Screen = "namespace Sample;\npublic class Screen;\n";
    const string Store = "namespace Sample;\npublic class Store {\n    public object Make() => new Screen();\n}\n";

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [Test]
    public void A_build_saves_the_facts_file_and_the_command_gives_the_same_finding() {
        using var build = new SampleBuild();
        build.Save(Samples.Layers with { Traits = [new TraitRule([Samples.Entry(Samples.Ui)], [0], new Trait(TraitKind.Static, []))] });
        build.Write("Ui/Screen.cs", Screen);
        build.Write("Data/Store.cs", Store);

        var diagnostic = build.Analyze(build.Compile("Sample", "Ui/Screen.cs", "Data/Store.cs")).Single();
        var finding = build.Check().Findings.Single();

        Assert.That(finding.Text, Is.EqualTo(diagnostic.GetMessage()));
        Assert.That(finding.Line, Is.EqualTo(diagnostic.Location.GetLineSpan().StartLinePosition.Line + 1));
    }

    [Test]
    public void A_build_saves_the_facts_file() {
        using var build = new SampleBuild();
        build.Save(Samples.Layers);
        build.Write("Ui/Screen.cs", Screen);
        build.Write("Data/Store.cs", Store);

        build.Analyze(build.Compile("Sample", "Ui/Screen.cs", "Data/Store.cs"));

        Assert.That(build.Saved().Files.Select(f => f.Path), Is.EqualTo(new[] { "Data/Store.cs", "Ui/Screen.cs" }));
    }

    [TestCase("class Screen : Missing;")]
    [TestCase("class Screen : IMissing<Other>, Missing { int a, ; }")]
    [TestCase("enum Screen { A, , B }")]
    [TestCase("class Screen { void Run() { new Missing().Go(; } }")]
    public void A_compile_error_saves_no_facts_file(string type) {
        using var build = new SampleBuild();
        build.Write("Ui/Screen.cs", $"namespace Sample;\npublic {type}\n");

        build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));

        Assert.That(build.FactsFiles, Is.Empty);
    }

    [TestCase("build_property.DesignTimeBuild", "true")]
    [TestCase("build_property.UmpireSaveFacts", "false")]
    public void An_editor_saves_no_facts_file(string option, string value) {
        using var build = new SampleBuild();
        build.Write("Ui/Screen.cs", Screen);
        build.Options[option] = value;

        build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));

        Assert.That(build.FactsFiles, Is.Empty);
    }

    [Test]
    public void A_block_with_no_definition_is_not_checked() {
        using var build = new SampleBuild();
        build.Write("Tools/Clock.cs", Screen);
        File.Delete(build.DefinitionFile);

        Assert.That(build.Analyze(build.Compile("Sample", "Tools/Clock.cs")), Is.Empty);
    }

    [Test]
    public void A_compile_with_no_facts_of_the_concepts_gives_the_notice_also_with_no_save() {
        using var build = new SampleBuild();
        build.Write("Ui/Screen.cs", Screen);
        File.Delete(build.FactsFileOf(SampleState.DefinitionProject));
        build.Options["build_property.UmpireSaveFacts"] = "false";

        var diagnostics = build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));

        Assert.That(diagnostics.Select(d => d.Id), Has.Member("UMP030807"));
    }

    [Test]
    public void A_bad_definition_is_a_warning() {
        using var build = new SampleBuild();
        build.Write("Ui/Screen.cs", Screen);
        File.WriteAllText(build.DefinitionFile, "{");

        var diagnostic = build.Analyze(build.Compile("Sample", "Ui/Screen.cs")).Single();

        Assert.That((diagnostic.Id, diagnostic.Severity), Is.EqualTo(("UMP030801", DiagnosticSeverity.Warning)));
    }
}
