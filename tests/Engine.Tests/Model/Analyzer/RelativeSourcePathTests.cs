namespace CheckModel.Tests;

using UmpireEngine;

// Unity gives the compiler source paths relative to the project root. With /shared the compile runs in the VBCSCompiler
// server, so the base folder comes from the source resolver of the compilation, not from the working folder of the process.
// The test changes the working folder of the process, so it does not run in parallel with other tests.
[NonParallelizable]
public sealed class RelativeSourcePathTests {
    [Test]
    public void A_relative_source_path_resolves_against_the_base_folder() {
        using var build = new SampleBuild();
        var file = build.Write("Ui/Screen.cs", "namespace Sample;\npublic sealed class Screen;\n");

        Assert.That(TreePaths.Source(Path.Combine("Ui", "Screen.cs"), build.Block), Is.EqualTo(Path.GetFullPath(file)));
        Assert.That(TreePaths.Source(Path.Combine("Gen", "Gen.Generator", "Screen.g.cs"), build.Block), Is.Null);
    }

    [Test]
    public void The_analyzer_saves_a_facts_file_for_relative_source_paths_in_another_working_folder() {
        using var build = new SampleBuild { RelativePaths = true };
        using var other = new TempState();
        build.AdditionalFiles.Clear();
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic sealed class Screen;\n");
        var compilation = build.Compile("Sample", "Ui/Screen.cs");
        var before = Directory.GetCurrentDirectory();
        Directory.SetCurrentDirectory(other.Block);
        try {
            Assert.That(TreePaths.BaseOf(compilation), Is.EqualTo(build.Block));
            build.Analyze(compilation);
        } finally {
            Directory.SetCurrentDirectory(before);
        }

        Assert.That(build.Saved().Files.Select(f => f.Path), Is.EqualTo(new[] { "Ui/Screen.cs" }));
    }
}
