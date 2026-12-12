using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class OneLineBuildTests {
    Workspace workspace = null!;
    DotnetResult first = null!;

    [OneTimeSetUp]
    public void Build() {
        workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "OneLine"));
        File.Delete(Path.Combine(workspace.Root, "Directory.Build.props"));
        first = workspace.Dotnet("build", "App/Tests/OneLine.Tests.csproj");
    }

    [OneTimeTearDown]
    public void Delete() => workspace.Dispose();

    [Test]
    public void The_one_line_projects_build() {
        Assert.That(first.Succeeded, Is.True, first.Output);
    }

    [Test]
    public void A_value_in_the_umpireconfig_file_reaches_the_analyzers_in_the_first_build() =>
        Assert.That(Lines(first, "warning UMP010101").Where(line => line.Contains("OneLineApp.cs", StringComparison.Ordinal)),
            Is.Not.Empty, first.Output);

    [Test]
    public void The_compiler_gets_the_umpireconfig_file_as_an_additional_file() {
        var files = Evaluate("OneLine.csproj", "-getItem:AdditionalFiles");
        Assert.That(files.Output, Does.Contain(".umpireconfig"), files.Output);
    }

    [Test]
    public void The_umpireconfig_file_is_in_the_output_folder() =>
        Assert.That(File.Exists(Path.Combine(workspace.Src, "artifacts", "bin", "OneLine", "debug", ".umpireconfig")),
            Is.True, first.Output);

    [Test]
    public void A_file_pattern_section_gives_the_TOML_error() {
        var file = Path.Combine(workspace.Src, ".umpireconfig");
        var text = File.ReadAllText(file);
        File.WriteAllText(file, text + "\n[*.cs]\numpire.UMP010102.max = 1\n");
        try {
            var run = workspace.Dotnet("build", "OneLine.csproj", "--no-restore");

            Assert.That(run.Output, Does.Contain("warning UMP010002"), run.Output);
        } finally {
            File.WriteAllText(file, text);
        }
    }

    [Test]
    public void An_engine_file_of_a_Directory_Build_props_file_wins() {
        var props = Path.Combine(workspace.Src, "Directory.Build.props");
        var text = File.ReadAllText(props);
        File.WriteAllText(props, text.Replace("</Project>", """
              <PropertyGroup>
                <UmpireEngineFile>C:/tools/my-engine.dll</UmpireEngineFile>
              </PropertyGroup>
            </Project>
            """, StringComparison.Ordinal));
        try {
            var path = Evaluate("OneLine.csproj", "-getProperty:UmpireEngineFile");
            Assert.That(path.Output.Trim(), Is.EqualTo("C:/tools/my-engine.dll"), path.Output);
        } finally {
            File.WriteAllText(props, text);
        }
    }

    [TestCase("OneLine.csproj", "-p:UmpireEngine=false")]
    [TestCase("App/Tests/OneLine.Tests.csproj")]
    public void A_project_runs_no_rule_engine(string project, params string[] switches) {
        var value = Evaluate([project, "-getProperty:UmpireEngine", .. switches]);
        Assert.That(value.Output.Trim(), Is.EqualTo("false"), value.Output);
    }

    [Test]
    public void The_root_project_gets_the_engine_package_only_for_its_build() {
        var deps = File.ReadAllText(Path.Combine(workspace.Src, "artifacts", "bin", "OneLine", "debug", "OneLine.deps.json"));
        var references = Evaluate("OneLine.csproj", "-getItem:PackageReference");
        Assert.That(references.Output, Does.Contain("\"Umpire.Engine\""), references.Output);
        Assert.That(deps, Does.Not.Contain("umpire-engine"), deps);
    }

    [Test]
    public void The_root_project_gives_the_definition_of_the_pack_only_to_the_check() {
        var bin = Path.Combine(workspace.Src, "artifacts", "bin", "OneLine", "debug");
        var entries = workspace.Dotnet(DefinitionEntries.Arguments("OneLine.csproj")).EnsureSuccess();
        Assert.Multiple(() => {
            foreach (var dll in new[] { "Umpire.Definition.dll", "Umpire.Vsa.Definition.dll" }) {
                Assert.That(DefinitionEntries.Dlls(entries, dll), Is.Not.Empty, dll);
                Assert.That(File.Exists(Path.Combine(bin, dll)), Is.False, dll);
            }
        });
    }

    DotnetResult Evaluate(params string[] args) =>
        workspace.Dotnet(["msbuild", .. args]).EnsureSuccess();

    static IEnumerable<string> Lines(DotnetResult result, string text) =>
        result.Output.Split('\n').Where(line => line.Contains(text, StringComparison.Ordinal));
}
