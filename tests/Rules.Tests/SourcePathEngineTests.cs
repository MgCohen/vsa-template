using Tests.Shared;

namespace Rules.Tests;

public sealed class SourcePathEngineTests {
    [Test]
    public void The_source_path_runs_the_engine_on_the_newest_runtime() {
        using var notes = FixtureLock.Take("Notes");
        var value = Dotnet.Run(Repo.Root, null, "msbuild", Repo.Path("tests", "Fixtures", "Notes", "Notes.csproj"),
            "-getProperty:UmpireEngineRollForward", "-nodeReuse:false").EnsureSuccess();
        Assert.That(value.Output.Trim(), Is.EqualTo("LatestMajor"), value.Output);
    }

    [Test]
    public void The_source_path_gives_the_runtime_flag_before_the_engine_file() {
        using var notes = FixtureLock.Take("Notes");
        var preprocessed = Path.Combine(TempFolder.Create(), "Notes.xml");
        try {
            Dotnet.Run(Repo.Root, null, "msbuild", Repo.Path("tests", "Fixtures", "Notes", "Notes.csproj"),
                $"-preprocess:{preprocessed}", "-nodeReuse:false").EnsureSuccess();
            var text = File.ReadAllText(preprocessed);

            Assert.That(text, Does.Contain("exec --roll-forward $(UmpireEngineRollForward) &quot;$(UmpireEngineFile)&quot;"));
        } finally {
            TempFolder.Delete(Path.GetDirectoryName(preprocessed)!);
        }
    }
}
