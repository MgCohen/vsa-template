using Tests.Shared;

namespace Rules.Tests;

[Category("Package")]
[Parallelizable(ParallelScope.Self)]
public sealed class TestProjectsCheckBuildTests {
    const string TestProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
            <ProjectReference Include="../../../Shop.csproj" />
          </ItemGroup>
        </Project>
        """;

    const string Solution = """
        <Solution>
          <Project Path="Shop.csproj" />
          <Project Path="App/Tests/One/One.Tests.csproj" />
          <Project Path="App/Tests/Two/Two.Tests.csproj" />
        </Solution>
        """;

    const string MultiTargetTestProject = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <TargetFramework />
            <TargetFrameworks>net8.0;net10.0</TargetFrameworks>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
            <ProjectReference Include="../../../Shop.csproj" />
          </ItemGroup>
        </Project>
        """;

    const string Net8Root = """
        <Project Sdk="Microsoft.NET.Sdk">
          <PropertyGroup>
            <OutputType>Exe</OutputType>
            <TargetFramework>net8.0</TargetFramework>
          </PropertyGroup>
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
            <PackageReference Include="Umpire.Engine" PrivateAssets="all" />
          </ItemGroup>
        </Project>
        """;

    const string OneTestProjectSolution = """
        <Solution>
          <Project Path="Shop.csproj" />
          <Project Path="App/Tests/One/One.Tests.csproj" />
        </Solution>
        """;

    static readonly string[] testProjects = ["One", "Two"];

    [Test]
    public void A_second_build_of_a_block_with_two_test_projects_changes_no_state_file() {
        using var workspace = ShopWith(Solution, testProjects);

        workspace.Dotnet("build", "Shop.slnx", "-m:1").EnsureSuccess();
        var first = StateFiles.Of(workspace);
        workspace.Dotnet("build", "Shop.slnx", "-m:1").EnsureSuccess();

        Assert.That(first.Keys, Has.Some.Contains("One.Tests.facts.json").And.Some.Contains("Two.Tests.facts.json"));
        Assert.That(StateFiles.Of(workspace), Is.EqualTo(first));
    }

    [Test]
    public void A_parallel_build_of_two_test_projects_starts_the_second_run_only_after_their_compile() {
        using var workspace = ShopWith(Solution, testProjects);

        StartsTheSecondRunOnlyAfterACompile(workspace, runsAfterAPublicType: 3, "State", "-m");
    }

    [Test]
    public void A_test_project_with_two_target_frameworks_starts_the_second_run_only_after_its_compile() {
        using var workspace = ShopWith(OneTestProjectSolution, ["One"]);
        Write(workspace, "Shop.csproj", Net8Root);
        Write(workspace, "App/Tests/One/One.Tests.csproj", MultiTargetTestProject);

        StartsTheSecondRunOnlyAfterACompile(workspace, runsAfterAPublicType: 2, "State", "-m:1");
    }

    [Test]
    public void A_block_with_another_state_folder_starts_the_second_run_only_after_a_compile() {
        using var workspace = ShopWith(OneTestProjectSolution, ["One"]);
        Write(workspace, ".umpireconfig", "umpire.paths.state = \"Saved\"\n");

        StartsTheSecondRunOnlyAfterACompile(workspace, runsAfterAPublicType: 2, "Saved", "-m:1");
    }

    static void StartsTheSecondRunOnlyAfterACompile(Workspace workspace, int runsAfterAPublicType, string stateFolder,
        string parallel) {
        string[] build = ["build", "Shop.slnx", parallel];
        workspace.Dotnet(build).EnsureSuccess();
        var first = StateFiles.Of(workspace, stateFolder);
        var second = workspace.Dotnet(build);
        var stateOfSecond = StateFiles.Of(workspace, stateFolder);
        Write(workspace, "App/Stock.cs", "namespace Shop.Host;\n\npublic sealed class Stock;\n");
        var third = workspace.Dotnet(build);
        var stateOfThird = StateFiles.Of(workspace, stateFolder);
        var fourth = workspace.Dotnet(build);

        Assert.Multiple(() => {
            Assert.That(EngineRuns.In(second), Is.EqualTo(1), second.Output);
            Assert.That(stateOfSecond, Is.EqualTo(first));
            Assert.That(EngineRuns.In(third), Is.EqualTo(runsAfterAPublicType), third.Output);
            Assert.That(EngineRuns.In(fourth), Is.EqualTo(1), fourth.Output);
            Assert.That(StateFiles.Of(workspace, stateFolder), Is.EqualTo(stateOfThird));
        });
    }

    static Workspace ShopWith(string solution, string[] names) {
        var workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Shop"));
        File.Delete(Path.Combine(workspace.Root, "Directory.Build.props"));
        foreach (var name in names) {
            Write(workspace, $"App/Tests/{name}/{name}.Tests.csproj", TestProject);
            var probe = $"namespace Shop.Tests.{name};\n\npublic sealed class {name}Probe;\n";
            Write(workspace, $"App/Tests/{name}/{name}Probe.cs", probe);
        }
        Write(workspace, "Shop.slnx", solution);
        return workspace;
    }

    static void Write(Workspace workspace, string path, string content) {
        var file = Path.Combine(workspace.Src, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
