using System.Xml.Linq;
using Tests.Shared;

namespace Rules.Tests;

[Parallelizable(ParallelScope.Self)]
[Category("Package")]
public sealed class FormattingBuildTests {
    static readonly string[] styleFiles = ["Directory.Build.props", "src/packages/SourceMode/Umpire.SourceMode.props"];
    static readonly string[] styleSwitches =
        ["AnalysisLevel", "EnforceCodeStyleInBuild", "GenerateDocumentationFile", "NoWarn"];
    static readonly RuleInFile[] warnings = [
        new("UMP010101", "LongLine.cs"),
        new("UMP010102", "LongMethod.cs"),
        new("UMP010103", "LongFile.cs"),
        new("UMP010104", "TwoTypes.cs"),
        new("UMP010105", "MemberOrder.cs"),
        new("IDE0055", "BuiltInRules.cs"),
        new("IDE2000", "BuiltInRules.cs"),
        new("IDE0011", "BuiltInRules.cs"),
        new("IDE0005", "QualityRules.cs"),
        new("IDE0051", "QualityRules.cs"),
        new("IDE0052", "QualityRules.cs"),
        new("IDE0059", "QualityRules.cs"),
        new("IDE0060", "QualityRules.cs"),
        new("IDE0004", "QualityRules.cs"),
        new("CA2000", "QualityRules.cs"),
        new("CA1849", "QualityRules.cs"),
        new("CA1052", "QualityRules.cs"),
        new("CA1012", "QualityRules.cs"),
        new("CA1812", "QualityRules.cs"),
        new("IDE0036", "StyleRules.cs"),
        new("IDE0054", "StyleRules.cs"),
        new("IDE1005", "StyleRules.cs"),
        new("IDE0083", "StyleRules.cs"),
        new("IDE2002", "StyleRules.cs"),
        new("IDE1006", "StyleRules.cs"),
        new("IDE0021", "StyleRules.cs"),
        new("IDE0023", "StyleRules.cs"),
        new("IDE0024", "StyleRules.cs"),
        new("IDE0025", "StyleRules.cs"),
        new("IDE0026", "StyleRules.cs"),
        new("IDE0027", "StyleRules.cs"),
        new("IDE0061", "StyleRules.cs"),
        new("IDE0051", "UnusedCode.cs"),
        new("IDE0052", "UnusedCode.cs"),
        new("IDE0060", "UnusedCode.cs"),
        new("CA1812", "UnusedCode.cs"),
    ];
    static readonly string[] relaxedRules = ["IDE0040", "IDE0008", "IDE0022"];
    static readonly string[] freeForms = ["IDE0065", "IDE0161"];
    Workspace workspace = null!;
    DotnetResult build = null!;

    [OneTimeSetUp]
    public void Build() {
        workspace = StyledWorkspace();
        build = workspace.Dotnet(["build", "App/Features/Styled/Styled.csproj", "-nodeReuse:false", .. RepositoryStyle()]);
    }

    [OneTimeTearDown]
    public void Delete() => workspace?.Dispose();

    [Test]
    public void Build_passes() => Assert.That(build.Succeeded, Is.True, build.Output);

    [Test]
    public void Each_rule_gives_a_warning_in_its_file() {
        Assert.Multiple(() => {
            foreach (var expected in warnings) {
                var lines = Lines($"warning {expected.Rule}")
                    .Where(line => line.Contains(expected.File, StringComparison.Ordinal));
                Assert.That(lines, Is.Not.Empty, $"No warning {expected.Rule} in {expected.File}.");
            }
        });
    }

    [Test]
    public void Each_rule_relaxed_until_0_1_0_gives_no_warning() {
        Assert.Multiple(() => {
            foreach (var rule in relaxedRules) {
                Assert.That(Lines($"warning {rule}"), Is.Empty, $"The relaxed rule {rule} gives a warning.");
            }
        });
    }

    [Test]
    public void Rules_give_no_errors() => Assert.That(Lines(": error "), Is.Empty);

    [Test]
    public void Migrations_give_no_warnings() =>
        Assert.That(Lines(": warning ").Where(line => line.Contains("Migrations", StringComparison.Ordinal)), Is.Empty);

    [Test]
    public void A_using_outside_the_namespace_and_both_namespace_forms_give_no_warning() {
        Assert.Multiple(() => {
            foreach (var rule in freeForms) {
                Assert.That(Lines(rule), Is.Empty, $"The free form rule {rule} gives a message.");
            }
        });
    }

    [Test]
    public void Test_project_may_have_underscores_in_names()
    {
        var result = workspace.Dotnet(["build", "Styled.Tests/Styled.Tests.csproj", "-nodeReuse:false", .. RepositoryStyle()]);
        Assert.That(result.Succeeded, Is.True, result.Output);
        Assert.That(result.Output, Does.Not.Contain("CA1707"), result.Output);
    }

    [Test]
    public void The_Umpire_packages_give_a_consumer_no_style() {
        using var plain = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Formatting"));
        var result = plain.Dotnet("build", "App/Features/Styled/Styled.csproj", "-nodeReuse:false");
        var style = result.Output.Split('\n').Where(line => line.Contains(" warning IDE", StringComparison.Ordinal));
        Assert.That(style, Is.Empty, result.Output);
    }

    static Workspace StyledWorkspace() {
        var workspace = Workspace.Create(Repo.Path("tests", "Fixtures", "Built", "Formatting"));
        File.Copy(Repo.Path(".editorconfig"), Path.Combine(workspace.Src, ".editorconfig"));
        return workspace;
    }

    static IEnumerable<string> RepositoryStyle() {
        var settings = styleFiles.SelectMany(file => XDocument.Load(Repo.Path(file)).Descendants())
            .Where(element => styleSwitches.Contains(element.Name.LocalName))
            .Select(element => Switch(element.Name.LocalName, element.Value));
        return [.. settings, "-p:TreatWarningsAsErrors=false"];
    }

    static string Switch(string name, string value) =>
        $"-p:{name}={value.Replace($"$({name});", "", StringComparison.Ordinal)}";

    IEnumerable<string> Lines(string text) =>
        build.Output.Split('\n').Where(line => line.Contains(text, StringComparison.Ordinal));

    sealed record RuleInFile(string Rule, string File);
}
