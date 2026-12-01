namespace CheckModel.Tests;

using UmpireEngine;

// Unity gives the compiler source paths relative to the project root (the working folder of the compiler process).
// The test changes the working folder of the process, so it does not run in parallel with other tests.
[NonParallelizable]
public sealed class RelativeSourcePathTests {
    [Test]
    public void A_relative_source_path_resolves_against_the_working_folder() {
        using var build = new SampleBuild();
        var file = build.Write("Ui/Screen.cs", "namespace Sample;\npublic sealed class Screen;\n");

        Assert.That(TreePaths.Source(Path.Combine("Ui", "Screen.cs"), build.Block), Is.EqualTo(Path.GetFullPath(file)));
        Assert.That(TreePaths.Source(Path.Combine("Gen", "Gen.Generator", "Screen.g.cs"), build.Block), Is.Null);
    }

    [Test]
    public void The_analyzer_saves_a_snapshot_for_relative_source_paths() {
        using var build = new SampleBuild { RelativePaths = true };
        build.AdditionalFiles.Clear();
        build.Write("Ui/Screen.cs", "namespace Sample;\npublic sealed class Screen;\n");
        var before = Directory.GetCurrentDirectory();
        Directory.SetCurrentDirectory(build.Block);
        try {
            build.Analyze(build.Compile("Sample", "Ui/Screen.cs"));
        } finally {
            Directory.SetCurrentDirectory(before);
        }

        Assert.That(build.Saved().Files.Select(f => f.Path), Is.EqualTo(new[] { "Ui/Screen.cs" }));
    }
}
