using Tests.Shared;

namespace Rules.Tests;

[Category("Package")]
[Parallelizable(ParallelScope.Self)]
public sealed class TestProjectsCheckBuildTests {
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
