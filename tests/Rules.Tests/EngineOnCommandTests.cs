using Tests.Shared;

namespace Rules.Tests;

public sealed class EngineOnCommandTests {
    [TestCase("src/tooling/Umpire.Cli.csproj")]
    [TestCase("src/tooling/Templates/SampleApp.csproj")]
    [TestCase("src/engine/Entries/Console/Engine.Console.csproj")]
    public void A_plain_build_of_a_root_project_runs_no_engine(string project) =>
        Assert.That(UmpireEngine(project), Is.EqualTo("false"));

    [TestCase("src/tooling/Umpire.Cli.csproj")]
    [TestCase("src/tooling/Templates/SampleApp.csproj")]
    [TestCase("src/engine/Entries/Console/Engine.Console.csproj")]
    public void The_run_engine_switch_runs_the_engine(string project) =>
        Assert.That(UmpireEngine(project, "-p:UmpireRunEngine=true"), Is.EqualTo("true"));

    [TestCase("src/tooling/Umpire.Cli.csproj")]
    [TestCase("src/tooling/Templates/SampleApp.csproj")]
    [TestCase("src/engine/Entries/Console/Engine.Console.csproj")]
    public void The_build_of_umpire_check_runs_the_engine(string project) =>
        Assert.That(UmpireEngine(project, $"-p:UmpireCheckProject={Repo.Path(project.Split('/'))}"), Is.EqualTo("true"));

    static string UmpireEngine(string project, params string[] switches) {
        var value = Dotnet.Run(Repo.Root, null, ["msbuild", Repo.Path(project.Split('/')), "-getProperty:UmpireEngine", .. switches]).EnsureSuccess();
        return value.Output.Trim();
    }
}
