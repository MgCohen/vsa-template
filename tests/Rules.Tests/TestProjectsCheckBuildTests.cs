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

    static readonly string[] testProjects = ["One", "Two"];

    [Test]
    public void A_second_build_of_a_block_with_two_test_projects_changes_no_state_file() {
        using var workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Shop"));
        File.Delete(Path.Combine(workspace.Root, "Directory.Build.props"));
        foreach (var name in testProjects) {
            Write(workspace, $"App/Tests/{name}/{name}.Tests.csproj", TestProject);
            var probe = $"namespace Shop.Tests.{name};\n\npublic sealed class {name}Probe;\n";
            Write(workspace, $"App/Tests/{name}/{name}Probe.cs", probe);
        }
        Write(workspace, "Shop.slnx", Solution);

        workspace.Dotnet("build", "Shop.slnx", "-m:1").EnsureSuccess();
        var first = StateOf(workspace);
        workspace.Dotnet("build", "Shop.slnx", "-m:1").EnsureSuccess();

        Assert.That(first.Keys, Has.Some.Contains("One.Tests.facts.json").And.Some.Contains("Two.Tests.facts.json"));
        Assert.That(StateOf(workspace), Is.EqualTo(first));
    }

    static void Write(Workspace workspace, string path, string content) {
        var file = Path.Combine(workspace.Src, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, content);
    }

    static Dictionary<string, string> StateOf(Workspace workspace) {
        var state = Path.Combine(workspace.Src, "State");
        return Directory.EnumerateFiles(state, "*", SearchOption.AllDirectories)
            .ToDictionary(file => Path.GetRelativePath(state, file), File.ReadAllText);
    }
}
