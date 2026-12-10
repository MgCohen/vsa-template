using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.All)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
[Category("Build")]
public sealed class CheckTargetTests {
    static readonly string SourceEngine =
        Repo.Path("src", "engine", "artifacts", "bin", "Engine.Console", Repo.Configuration, "umpire-engine.dll");
    string root = null!;

    string Project => Path.Combine(root, "App.csproj");

    [SetUp]
    public void WriteApp() {
        root = TempFolder.Create();
        File.WriteAllText(Project, $"""
            <Project>
              <Import Project="{Repo.Path("src", "packages", "Umpire", "build", "Umpire.props")}" />
              <Import Project="Sdk.props" Sdk="Microsoft.NET.Sdk" />
              <PropertyGroup>
                <TargetFramework>net10.0</TargetFramework>
                <OutputType>Exe</OutputType>
              </PropertyGroup>
              <Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />
            </Project>
            """);
    }

    [TearDown]
    public void Delete() => TempFolder.Delete(root);

    [TestCase(1, true)]
    [TestCase(2, false)]
    public void An_engine_that_exits_with_a_warning_line_is_a_crash_only_with_another_code_than_1(int code, bool isRun) {
        var run = Check(EngineThatSays("umpire-engine: warning UMP030401: probe", code));

        Assert.That(run.Succeeded, Is.EqualTo(isRun), run.Output);
        Assert.That(run.Output, Does.Contain("warning UMP030401"));
        Assert.That(run.Output.Contains("error UMP030004", StringComparison.Ordinal), Is.Not.EqualTo(isRun), run.Output);
    }

    [Test]
    public void A_crash_line_with_the_word_error_is_not_a_finding() {
        var crashed = Check(
            EngineThatSays("System.IO.IOException: error reading: the file 'a,b' is locked", 1), "-p:UmpireCheckMode=Error");

        Assert.That(crashed.Succeeded, Is.False, crashed.Output);
        Assert.That(crashed.Output, Does.Contain("error UMP030004"), crashed.Output);
    }

    [Test]
    public void A_build_with_UmpireCheck_false_does_not_run_the_check() {
        var engine = EngineThatSays("umpire-engine: probe", 0);

        var quiet = Check(engine, "-p:UmpireCheck=false");

        Assert.That(Check(engine).Output, Does.Contain("umpire-engine: probe"));
        Assert.That(quiet.Succeeded, Is.True, quiet.Output);
        Assert.That(quiet.Output, Does.Not.Contain("umpire-engine: "), quiet.Output);
    }

    [Test]
    public void The_project_of_umpire_check_fails_when_it_does_not_run_the_check() {
        var off = Dotnet.Run(root, null, "msbuild", Project, "-restore", "-t:_UmpireCheckProjectRuns", "-p:UmpireEngine=false",
            $"-p:UmpireCheckProject={Project}");

        Assert.That(off.Succeeded, Is.False, off.Output);
        Assert.That(off.Output, Does.Contain("error UMP030003"), off.Output);
    }

    [Test]
    public void A_build_runs_the_target_that_fails_the_project_of_umpire_check() {
        var targets = File.ReadAllText(Repo.Path("src", "packages", "Umpire", "build", "Umpire.After.targets"));

        Assert.That(targets, Does.Contain("<Target Name=\"_UmpireCheckProjectRuns\" AfterTargets=\"Build\""));
    }

    [Test]
    public void A_missing_or_broken_engine_is_an_error_and_a_warning_only_with_the_Warn_property() {
        var missing = $"-p:UmpireEngineFile={Path.Combine(root, "none.dll")}";
        var broken = $"-p:UmpireEngineFile={Project}";
        Assert.That(File.Exists(SourceEngine), Is.True, $"The engine {SourceEngine} does not exist. Build Umpire.slnx first.");

        Fails(Check(missing), "error UMP030003");
        Fails(Check(broken), "error UMP030004");
        Fails(Check($"-p:UmpireEngineFile={SourceEngine}", "-p:UmpireCheckMode=Loud"), "error UMP030004");
        Passes(Check(missing, "-p:UmpireCheckMode=Warn", "-p:TreatWarningsAsErrors=true"), "warning UMP030003");
        Passes(Check(broken, "-p:UmpireCheckMode=Warn", "-p:TreatWarningsAsErrors=true"), "warning UMP030004");

        File.WriteAllText(Path.Combine(root, ".umpireconfig"), "umpire.check.mode = \"Warn\"\n");
        Fails(Check(broken), "error UMP030004");
    }

    static void Passes(DotnetResult run, string finding) {
        Assert.That(run.Succeeded, Is.True, run.Output);
        Assert.That(run.Output, Does.Contain(finding));
    }

    static void Fails(DotnetResult run, string finding) {
        Assert.That(run.Succeeded, Is.False, run.Output);
        Assert.That(run.Output, Does.Contain(finding));
    }

    DotnetResult Check(params string[] switches) =>
        Dotnet.Run(root, null, ["msbuild", Project, "-restore", "-t:UmpireCheck", .. switches]);

    string EngineThatSays(string line, int code) {
        var host = Path.Combine(root, OperatingSystem.IsWindows() ? "engine.cmd" : "engine.sh");
        File.WriteAllText(host, OperatingSystem.IsWindows()
            ? $"@echo {line}\r\n@exit /b {code}\r\n"
            : $"#!/bin/sh\necho \"{line}\"\nexit {code}\n");
        if (!OperatingSystem.IsWindows()) {
            File.SetUnixFileMode(host, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
        return $"-p:_UmpireDotnet={host};UmpireEngineFile={Project}";
    }
}
