using Tests.Shared;

namespace Engine.Tests;

[NonParallelizable]
public sealed class Net8EngineTests {
    [Test]
    public void The_engine_checks_its_own_block_on_a_dotnet_with_only_the_net8_runtime() {
        var dotnet = Net8Dotnet.FromVariable() is { } found && found.HasOnlyNet8Runtime()
            ? found
            : throw new IgnoreException(
            $"No dotnet folder with only the .NET 8 runtime. Set {Net8Dotnet.RootVariable} to such a folder, "
            + "for example the one in a Unity 6000.6 editor.");
        var bin = TempFolder.Create();
        try {
            TempFolder.Copy(EngineBin(), bin);
            using var engineStamps = FixtureLock.Take("engine");
            RunEngineTests.DeleteBlockStamps(Repo.Path("src", "engine"));

            var entries = Dotnet.Run(Repo.Path("src", "engine"), null, DefinitionEntries.Arguments(EngineProject())).EnsureSuccess();

            var run = dotnet.Run(null, "exec", Path.Combine(bin, "umpire-engine.dll"), "jobs", "build",
                "--project", Repo.Path("src", "engine"), "--block", Repo.Path("src", "engine"), "--bin", bin,
                "--definitions", DefinitionEntries.Joined(entries));

            Assert.That(run.ExitCode, Is.EqualTo(0), run.Output);
            Assert.That(run.Output, Does.Contain("umpire-engine: 0 errors")
                .And.Not.Contain($"The block {Repo.Path("src", "engine")} did not change"), run.Output);
        } finally {
            TempFolder.Delete(bin);
        }
    }

    [Test]
    public void The_engine_needs_only_the_dotnet_runtime_and_no_other_shared_framework() {
        var config = File.ReadAllText(Path.Combine(EngineBin(), "umpire-engine.runtimeconfig.json"));

        Assert.That(config, Does.Contain("\"Microsoft.NETCore.App\"").And.Not.Contain("Microsoft.AspNetCore.App"), config);
    }

    static string EngineProject() => Repo.Path("src", "engine", "Entries", "Console", "Engine.Console.csproj");

    static string EngineBin() =>
        EngineConsole.Built(Repo.Path("src", "engine", "artifacts", "bin", "Engine.Console", Repo.Configuration));
}
