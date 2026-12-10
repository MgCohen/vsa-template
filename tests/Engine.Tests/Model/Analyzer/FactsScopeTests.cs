namespace CheckModel.Tests;

using Microsoft.CodeAnalysis.CSharp;

// T8 (P-6) in Unity: a source generator gives each compilation a tree with a path under Library/Bee/artifacts/ and no file on
// disk. Such a tree is not a source folder: the compilation still saves its facts.
[Parallelizable(ParallelScope.Self)]
public sealed class FactsScopeTests {
    const string Generated = "namespace Sample;\npublic sealed class Hint;\n";

    [Test]
    public void A_generated_tree_under_Library_does_not_skip_the_facts_file() {
        using var build = new SampleBuild();
        build.AdditionalFiles.Clear();
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic sealed class Screen;\n");
        var compilation = build.Compile("Sample", "Ui/Screen.cs").AddSyntaxTrees(GeneratedTree(build));

        var diagnostics = build.Analyze(compilation);

        Assert.That(diagnostics.Select(d => d.Id), Does.Not.Contain("UMP030807"));
        Assert.That(build.Saved().Files.Select(f => f.Path), Is.EqualTo(new[] { "Ui/Screen.cs" }));
        Assert.That(build.Saved().NotCompiled, Is.Empty);
    }

    [Test]
    public void A_compilation_with_all_sources_in_an_ignored_folder_saves_no_facts_file_and_tells_why() {
        using var build = new SampleBuild();
        build.AdditionalFiles.Clear();
        build.Write("Packages/Tool/Tool.cs", "namespace Tool;\npublic sealed class Tool;\n");

        var diagnostics = build.Analyze(build.Compile("Sample", "Packages/Tool/Tool.cs"));

        Assert.That(build.FactsFiles, Is.Empty);
        Assert.That(diagnostics.Single(d => d.Id == "UMP030807").GetMessage(), Does.Contain("ignored folders"));
    }

    static Microsoft.CodeAnalysis.SyntaxTree GeneratedTree(SampleBuild build) => CSharpSyntaxTree.ParseText(
        Generated, path: Path.Combine(build.Block, "Library", "Bee", "artifacts", "1900b0aE.dag", "Gen", "Gen.Generator", "Hint.g.cs"));
}
