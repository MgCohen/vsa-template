namespace EngineCore.Tests;

using System.Runtime.CompilerServices;
using StateHelpers;
using Umpire.Vsa.Definition;
using Model = Umpire.CheckModel;
using Finding = Operations.Domain.Shared.Finding;

public sealed class FixtureFindingsTests {
    const string WriteKey = "UMPIRE_WRITE_FINDINGS";

    static readonly string Repo = RepoRoot();

    static readonly IReadOnlyDictionary<string, Func<CheckedApp>> Fixtures =
        new Dictionary<string, Func<CheckedApp>>(StringComparer.Ordinal) {
            ["GoodApp"] = () => FixtureApps.Good,
            ["BadApp"] = () => FixtureApps.Bad,
            ["LayeredApp"] = () => App(new LayeredDefinition(), "LayeredApp"),
            ["VsaApp"] = () => App(new VsaDefinition(), "VsaApp"),
        };

    static IEnumerable<string> Names => Fixtures.Keys;

    [Ignore("No rule check gives UMP020303 until the new AreCheck of D7 lane B. See issue 565.")]
    [TestCaseSource(nameof(Names))]
    public void The_findings_of_a_fixture_do_not_change(string name) {
        var lines = Fixtures[name]().Findings().Select(Line).OrderBy(l => l, StringComparer.Ordinal).ToList();
        var file = Path.Combine(Repo, "tests", "Architecture.Tests", "Findings", name + ".txt");
        if (Environment.GetEnvironmentVariable(WriteKey) == "1") {
            File.WriteAllText(file, string.Concat(lines.Select(line => line + "\n")));
            Assert.Fail($"{WriteKey}=1 wrote {file}. Remove the variable, and run the test again.");
        }

        Assert.That(lines, Is.EqualTo(File.ReadAllLines(file)), $"Set {WriteKey}=1 to write the expected findings again.");
    }

    [TestCaseSource(nameof(Names))]
    public void The_compile_path_gives_the_findings_of_one_full_run(string name) {
        var app = Fixtures[name]().Architecture;
        var full = Model.Report.Of(app.Slim);
        Model.ArchCheck.Run(ModelChecks.All, app, full, compile: true);
        var each = Model.Report.Of(app.Slim);
        foreach (var type in app.Types) {
            Model.ArchCheck.Run(ModelChecks.All, app, type.Name, each);
        }

        Assert.That(full.Findings.Where(f => f.Type is null), Is.Empty);
        Assert.That(Sorted(each), Is.EqualTo(Sorted(full)));
    }

    static CheckedApp App(Umpire.Architecture.Definition definition, string block) =>
        FixtureApps.Load(definition, AppContext.BaseDirectory, FixtureApps.Block(block));

    static IReadOnlyList<string> Sorted(Model.Report report) =>
        [.. report.Findings.Select(f => f.ToString() + " " + f.Type).OrderBy(l => l, StringComparer.Ordinal)];

    static string Line(Finding finding) {
        var file = finding.File is null ? "" : Path.GetRelativePath(Repo, finding.File).Replace('\\', '/');
        return $"{file}({finding.Line},{finding.Column}): {finding.Severity} {finding.Code}: {finding.Message}";
    }

    static string RepoRoot([CallerFilePath] string path = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
