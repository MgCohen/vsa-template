using System.Text.Json;
using Tests.Shared;

namespace Consumer.Tests;

[NonParallelizable]
[Category("Package")]
public sealed class PackageGraphTests {
    DotnetResult build = null!;
    string assets = "";

    IReadOnlyList<string> analyzers = [];
    DotnetResult noPackBuild = null!;
    string noPackAssets = "";
    IReadOnlyList<string> noPackAnalyzers = [];

    [OneTimeSetUp]
    public void Build() {
        using var workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "PackGraph"));
        build = workspace.Dotnet("build", "PackGraph.csproj", "-nodeReuse:false");
        analyzers = Analyzers(workspace, "PackGraph.csproj");
        var assetsFile = Path.Combine(workspace.Src, "artifacts~", "obj", "PackGraph", "project.assets.json");
        assets = File.ReadAllText(assetsFile);
        using var noPack = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "NoPack"));
        noPackBuild = noPack.Dotnet("build", "NoPack.csproj", "-nodeReuse:false");
        noPackAnalyzers = Analyzers(noPack, "NoPack.csproj");
        noPackAssets = File.ReadAllText(Path.Combine(noPack.Src, "artifacts~", "obj", "NoPack", "project.assets.json"));
    }

    [Test]
    public void An_app_with_no_default_pack_builds_and_gets_the_kernel_rules() {
        Assert.That(noPackBuild.Succeeded, Is.True, noPackBuild.Output);
        Assert.That(Lines(noPackBuild, "UMP010101", "LongLine.cs"), Is.Not.Empty, noPackBuild.Output);
    }

    [Test]
    public void An_app_with_no_default_pack_gets_no_VSA_package() =>
        Assert.That(noPackAssets, Does.Contain("\"Umpire/").And.Contain("\"Umpire.Engine/").And.Not.Contain("\"Umpire.Vsa/"));

    [Test]
    public void An_app_with_no_default_pack_compiles_with_the_analyzer_entry_of_the_engine() {
        var names = noPackAnalyzers.Select(Path.GetFileName).ToList();
        Assert.That(names, Has.Exactly(1).EqualTo("Umpire.Engine.Analyzer.dll"), string.Join("\n", noPackAnalyzers));
        Assert.That(noPackAnalyzers.Select(Path.GetDirectoryName).Distinct(), Has.Exactly(1).Items, string.Join("\n", noPackAnalyzers));
    }

    static IReadOnlyList<string> Analyzers(Workspace workspace, string project) {
        var result = workspace.Dotnet("msbuild", project, "-t:ResolveReferences", "-getItem:Analyzer", "-nodeReuse:false")
            .EnsureSuccess();
        using var json = JsonDocument.Parse(result.Output[result.Output.IndexOf('{')..]);
        return [.. json.RootElement.GetProperty("Items").GetProperty("Analyzer").EnumerateArray()
            .Select(item => item.GetProperty("FullPath").GetString()!)
            .Where(path => Path.GetFileName(path).StartsWith("Umpire.", StringComparison.Ordinal))];
    }

    [Test]
    public void An_app_gets_no_definition_package() =>
        Assert.That(assets, Does.Not.Contain("\"Umpire.Definition/").And.Not.Contain("\"Umpire.Vsa.Definition/"));

    [Test]
    public void An_app_with_the_default_pack_gets_the_core_and_the_VSA_package() =>
        Assert.That(assets, Does.Contain("\"Umpire/").And.Contain("\"Umpire.Vsa/").And.Contain("\"Umpire.Engine/"));

    [Test]
    public void An_app_compiles_with_one_analyzer_entry_from_the_engine_package() {
        var entry = analyzers.Where(path => Path.GetFileName(path) == "Umpire.Engine.Analyzer.dll").ToList();
        Assert.That(entry, Has.Count.EqualTo(1), string.Join("\n", analyzers));
        Assert.That(entry[0], Does.Contain("umpire.engine"), string.Join("\n", analyzers));
        Assert.That(analyzers.Select(Path.GetDirectoryName).Distinct(), Has.Exactly(1).Items, string.Join("\n", analyzers));
    }

    [Test]
    public void An_app_with_no_pack_line_gets_the_VSA_pack_and_both_rule_sets() {
        Assert.That(Lines("warning UMP010201", "PeekRequest.cs"), Is.Not.Empty, build.Output);
        Assert.That(Lines("UMP010101", "LongLine.cs"), Is.Not.Empty, build.Output);
        Assert.That(Lines("UMP010001"), Is.Empty, build.Output);
        Assert.That(Lines("CS8032"), Is.Empty, build.Output);
    }

    IEnumerable<string> Lines(string text) => Lines(build, text);

    IEnumerable<string> Lines(string text, string file) => Lines(build, text, file);

    static IEnumerable<string> Lines(DotnetResult result, string text) =>
        result.Output.Split('\n').Where(line => line.Contains(text, StringComparison.Ordinal));

    static IEnumerable<string> Lines(DotnetResult result, string text, string file) =>
        Lines(result, text).Where(line => line.Contains(file, StringComparison.Ordinal));
}
