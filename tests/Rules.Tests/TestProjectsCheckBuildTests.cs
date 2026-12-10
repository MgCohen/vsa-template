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

    const string Library = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
          </ItemGroup>
        </Project>
        """;

    const string TestProjectWithLibrary = """
        <Project Sdk="Microsoft.NET.Sdk">
          <ItemGroup>
            <PackageReference Include="Umpire.Vsa" />
            <ProjectReference Include="../../../Shop.csproj" />
            <ProjectReference Include="../Support/Support.csproj" />
          </ItemGroup>
        </Project>
        """;

    const string LibrarySolution = """
        <Solution>
          <Project Path="Shop.csproj" />
          <Project Path="App/Tests/Support/Support.csproj" />
          <Project Path="App/Tests/One/One.Tests.csproj" />
        </Solution>
        """;

    const string SealedAppTypes = """
        namespace Shop.Definition;

        using Umpire.Architecture;
        using Umpire.Architecture.Blocks;
        using Umpire.Vsa.Definition;

        public sealed class ShopDefinition : VsaDefinition {
            protected override void Rules(RuleBook rules) =>
                rules.For<App>(Depth.Self).Are<Umpire.Architecture.Traits.Sealed>();
        }
        """;

    const string Entry = """
        namespace Shop.Host;

        using Umpire.Kernels;

        internal sealed class Program {
            static async Task<int> Main(string[] args) => await AppBuilder<ShopApp>.WithHost(new AppHost(args)).Run();
        }
        """;

    const string ShopApp = """
        namespace Shop.Host;

        using Umpire.Kernels;
        using Umpire.Vsa.Composition;

        public sealed class ShopApp : App<VsaKernel>;
        """;

    const string TraitFinding = "UMP020303";
    const string TestProjectFile = "App/Tests/One/One.Tests.csproj";
    const string ErrorMode = "-p:UmpireCheckMode=Error";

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
    public void A_parallel_build_of_two_test_projects_starts_the_engine_one_time() {
        using var workspace = ShopWith(Solution, testProjects);

        StartsTheEngineOneTimeInEachBuild(workspace, "State", "-m");
    }

    [Test]
    public void A_test_project_with_two_target_frameworks_starts_the_engine_one_time() {
        using var workspace = ShopWith(OneTestProjectSolution, ["One"]);
        Write(workspace, "Shop.csproj", Net8Root);
        Write(workspace, "App/Tests/One/One.Tests.csproj", MultiTargetTestProject);

        StartsTheEngineOneTimeInEachBuild(workspace, "State", "-m:1");
    }

    [Test]
    public void A_block_with_another_state_folder_starts_the_engine_one_time() {
        using var workspace = ShopWith(OneTestProjectSolution, ["One"]);
        Write(workspace, ".umpireconfig", "umpire.paths.state = \"Saved\"\n");

        StartsTheEngineOneTimeInEachBuild(workspace, "Saved", "-m:1");
    }

    [Test]
    public void A_new_test_type_with_a_rule_fault_gives_its_finding_in_the_next_build() {
        using var workspace = SealedShopWithALibrary();
        string[] solution = ["build", "Shop.slnx", "-m:1"];
        var first = workspace.Dotnet(solution).EnsureSuccess();
        var state = StateFiles.Of(workspace);
        WriteTheFault(workspace);

        var build = workspace.Dotnet(solution);
        var stateOfBuild = StateFiles.Of(workspace);
        var next = workspace.Dotnet(solution);
        var stateOfNext = StateFiles.Of(workspace);
        workspace.Dotnet(solution);

        Assert.Multiple(() => {
            Assert.That(EngineRuns.In(first), Is.EqualTo(1), first.Output);
            Assert.That(state.Keys, Has.Some.Contains("One.Tests.facts.json").And.Some.Contains("Support.facts.json"));
            Assert.That(EngineRuns.In(build), Is.EqualTo(1), build.Output);
            Assert.That(FaultLines(build), Is.Empty, build.Output);
            var testFacts = stateOfBuild.Single(
                file => file.Key.Contains("One.Tests.facts.json", StringComparison.Ordinal));
            Assert.That(testFacts.Value, Does.Contain("OpenProbe"));
            Assert.That(EngineRuns.In(next), Is.EqualTo(1), next.Output);
            Assert.That(FaultLines(next), Is.Not.Empty, next.Output);
            Assert.That(StateFiles.Of(workspace), Is.EqualTo(stateOfNext));
        });
    }

    [Test]
    public void A_build_of_the_test_project_alone_gives_its_fault_in_the_next_build_of_the_app_as_an_error() {
        using var workspace = SealedShopWithALibrary();
        var first = workspace.Dotnet("build", "Shop.slnx", "-m:1", ErrorMode).EnsureSuccess();
        WriteTheFault(workspace);

        var tests = workspace.Dotnet("build", TestProjectFile, ErrorMode);
        var app = workspace.Dotnet("build", "Shop.csproj", ErrorMode);

        Assert.Multiple(() => {
            Assert.That(EngineRuns.In(first), Is.EqualTo(1), first.Output);
            Assert.That(tests.Succeeded, Is.True, tests.Output);
            Assert.That(EngineRuns.In(tests), Is.EqualTo(1), tests.Output);
            Assert.That(FaultLines(tests), Is.Empty, tests.Output);
            Assert.That(app.Succeeded, Is.False, app.Output);
            Assert.That(EngineRuns.In(app), Is.EqualTo(1), app.Output);
            Assert.That(FaultLines(app), Has.Some.Contains(": error "), app.Output);
        });
    }

    static void StartsTheEngineOneTimeInEachBuild(Workspace workspace, string stateFolder, string parallel) {
        string[] build = ["build", "Shop.slnx", parallel];
        var firstBuild = workspace.Dotnet(build).EnsureSuccess();
        var first = StateFiles.Of(workspace, stateFolder);
        var second = workspace.Dotnet(build);
        var stateOfSecond = StateFiles.Of(workspace, stateFolder);
        Write(workspace, "App/Stock.cs", "namespace Shop.Host;\n\npublic sealed class Stock;\n");
        var third = workspace.Dotnet(build);
        var stateOfThird = StateFiles.Of(workspace, stateFolder);
        var fourth = workspace.Dotnet(build);

        Assert.Multiple(() => {
            Assert.That(EngineRuns.In(firstBuild), Is.EqualTo(1), firstBuild.Output);
            Assert.That(EngineRuns.In(second), Is.EqualTo(1), second.Output);
            Assert.That(stateOfSecond, Is.EqualTo(first));
            Assert.That(EngineRuns.In(third), Is.EqualTo(1), third.Output);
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

    static Workspace SealedShopWithALibrary() {
        var workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Shop"));
        File.Delete(Path.Combine(workspace.Root, "Directory.Build.props"));
        Write(workspace, "Definition/ShopDefinition.cs", SealedAppTypes);
        Write(workspace, "App/ShopApp.cs", ShopApp);
        Write(workspace, "App/Program.cs", Entry);
        Write(workspace, "App/Tests/Support/Support.csproj", Library);
        Write(workspace, "App/Tests/Support/Scale.cs", "namespace Shop.Tests.Support;\n\npublic sealed class Scale;\n");
        Write(workspace, TestProjectFile, TestProjectWithLibrary);
        Write(workspace, "App/Tests/One/OneProbe.cs", "namespace Shop.Tests.One;\n\npublic sealed class OneProbe;\n");
        Write(workspace, "Shop.slnx", LibrarySolution);
        return workspace;
    }

    static void WriteTheFault(Workspace workspace) =>
        Write(workspace, "App/Tests/One/OpenProbe.cs", "namespace Shop.Tests.One;\n\npublic class OpenProbe;\n");

    static IEnumerable<string> FaultLines(DotnetResult build) =>
        build.Output.Split('\n').Where(line => line.Contains(TraitFinding, StringComparison.Ordinal)
            && line.Contains("OpenProbe", StringComparison.Ordinal));

    static void Write(Workspace workspace, string path, string content) {
        var file = Path.Combine(workspace.Src, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }
}
