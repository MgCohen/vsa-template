namespace EngineCore.Tests;

using System.Runtime.CompilerServices;
using StateHelpers;
using Umpire.Vsa.Definition;
using Model = Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

public sealed class FixtureFindingsTests {
    static readonly string Repo = RepoRoot();

    static readonly IReadOnlyDictionary<string, Func<CheckedApp>> Fixtures =
        new Dictionary<string, Func<CheckedApp>>(StringComparer.Ordinal) {
            ["GoodApp"] = () => FixtureApps.Good,
            ["BadApp"] = () => FixtureApps.Bad,
            ["LayeredApp"] = () => App(new LayeredDefinition(), "LayeredApp"),
            ["VsaApp"] = () => App(new VsaDefinition(), "VsaApp"),
        };

    static IEnumerable<string> Names => Fixtures.Keys;

    [TestCaseSource(nameof(Names))]
    public void The_findings_of_a_fixture_do_not_change(string name) {
        var lines = Fixtures[name]().Findings().Select(Line).OrderBy(l => l, StringComparer.Ordinal).ToList();
        var file = Path.Combine(Repo, "tests", "Architecture.Tests", "Findings", name + ".txt");
        var expected = File.Exists(file) ? File.ReadAllLines(file) : [];
        if (!lines.SequenceEqual(expected)) {
            var actual = Path.Combine(TestContext.CurrentContext.WorkDirectory, name + ".actual.txt");
            File.WriteAllText(actual, string.Concat(lines.Select(line => line + "\n")));
            Assert.That(lines, Is.EqualTo(expected),
                $"The findings changed. If the change is correct, copy {actual} over {file}.");
        }
    }

    [TestCaseSource(nameof(Names))]
    public void The_compile_path_gives_the_findings_of_one_full_run(string name) {
        var app = Fixtures[name]().App;
        var full = Model.Report.Of(app);
        Model.ArchCheck.Run(ModelChecks.All, app, full, compile: true);
        var each = Model.Report.Of(app);
        foreach (var type in app.Model.Types) {
            var typeName = new Umpire.CheckModel.TypeName(type.Ref.FullName, type.Ref.Assembly);
            Model.ArchCheck.Run(ModelChecks.All, app, typeName, each);
        }

        Assert.That(full.Findings.Where(f => f.Subject is null), Is.Empty);
        Assert.That(Sorted(each), Is.EqualTo(Sorted(full)));
    }

    static CheckedApp App(Umpire.Architecture.Definition definition, string block) =>
        FixtureApps.Load(definition, AppContext.BaseDirectory, FixtureApps.Block(block));

    static IReadOnlyList<string> Sorted(Model.Report report) =>
        [.. report.Findings.Select(f => f.ToString()).OrderBy(l => l, StringComparer.Ordinal)];

    static string Line(Finding finding) {
        var file = finding.File is null ? "" : Path.GetRelativePath(Repo, finding.File).Replace('\\', '/');
        return $"{file}({finding.Line},{finding.Column}): {finding.Severity} {finding.Code}: {finding.Message}";
    }

    static string RepoRoot([CallerFilePath] string path = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
