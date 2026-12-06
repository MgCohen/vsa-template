namespace EngineCore.Tests;

using System.Runtime.CompilerServices;
using Umpire.Vsa.Definition;
using Finding = Operations.Domain.Shared.Finding;

public sealed class FixtureFindingsTests {
    const string WriteKey = "UMPIRE_WRITE_FINDINGS";

    static readonly string Repo = RepoRoot();

    static readonly IReadOnlyDictionary<string, Func<IReadOnlyList<Finding>>> Fixtures =
        new Dictionary<string, Func<IReadOnlyList<Finding>>>(StringComparer.Ordinal) {
            ["GoodApp"] = () => FixtureApps.Good.Findings(),
            ["BadApp"] = () => FixtureApps.Bad.Findings(),
            ["LayeredApp"] = () => App(new LayeredDefinition(), "LayeredApp"),
            ["VsaApp"] = () => App(new VsaDefinition(), "VsaApp"),
        };

    static IEnumerable<string> Names => Fixtures.Keys;

    [TestCaseSource(nameof(Names))]
    public void The_findings_of_a_fixture_do_not_change(string name) {
        var lines = Fixtures[name]().Select(Line).OrderBy(l => l, StringComparer.Ordinal).ToList();
        var file = Path.Combine(Repo, "tests", "Architecture.Tests", "Findings", name + ".txt");
        if (Environment.GetEnvironmentVariable(WriteKey) == "1") {
            File.WriteAllText(file, string.Concat(lines.Select(line => line + "\n")));
            Assert.Fail($"{WriteKey}=1 wrote {file}. Remove the variable, and run the test again.");
        }

        Assert.That(lines, Is.EqualTo(File.ReadAllLines(file)), $"Set {WriteKey}=1 to write the expected findings again.");
    }

    static IReadOnlyList<Finding> App(Umpire.Architecture.Definition definition, string block) =>
        FixtureApps.Load(definition, AppContext.BaseDirectory, FixtureApps.Block(block)).Findings();

    static string Line(Finding finding) {
        var file = finding.File is null ? "" : Path.GetRelativePath(Repo, finding.File).Replace('\\', '/');
        return $"{file}({finding.Line},{finding.Column}): {finding.Severity} {finding.Code}: {finding.Message}";
    }

    static string RepoRoot([CallerFilePath] string path = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, "..", ".."));
}
