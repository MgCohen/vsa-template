namespace Model.Infrastructure;

using System.Runtime.CompilerServices;
using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Umpire.CheckModel;

public sealed class CompileChecks(IFactSource<ModelQuery, IModelFacts> source, IEnumerable<ArchCheck> checks) {
    readonly ConditionalWeakTable<CompileProject, CompileLoad> loads = new();

    public CompileLoad Load(CompileProject project) =>
        loads.GetValue(project, given => ArchitectureLoader.Load(given, source));

    public IReadOnlyList<Finding> Check(CompileProject project, TypeName name) {
        if (Load(project).Loaded is not { } loaded || loaded.App.Find(name) is not { } type
            || type.Project != project.Name) {
            return [];
        }
        var report = Report.Of(loaded.App);
        ArchCheck.Run(checks, loaded.App, type, report);
        return [.. report.Findings.Select(finding => finding with { Severity = SeverityOf(loaded.App, finding) })];
    }

    public IReadOnlyList<Finding> End(CompileProject project) {
        var load = Load(project);
        if (load.Loaded is not { } loaded) {
            return load.Notices;
        }
        var app = loaded.App;
        var referenced = project.References;
        var findings = new List<Finding>();
        findings.AddRange(app.Problems.Where(p => p.IsLibrary || referenced.Contains(p.Project))
            .Select(p => Data(DataCodes.NoFacts, DataCheck.Text(p))));
        findings.AddRange(app.Trust.OldLibraries.Select(library => Data(DataCodes.OldFacts, DataCheck.Text(library))));
        findings.AddRange(app.Saved.Select(s => s.ProjectFacts.Project)
            .Where(p => referenced.Contains(p) && !app.Trust.IsSure(p))
            .Select(p => Data(DataCodes.OldFacts, DataCheck.OldText(p))));
        findings.AddRange(app.BaseConflicts
            .Where(c => c.Type.Assembly == project.Name || referenced.Contains(c.Type.Assembly))
            .Select(c => Data(DataCodes.OldFacts, DataCheck.Text(c))));
        if (DataCheck.BlockText(app) is { } text) {
            findings.Add(Data(DataCodes.OldFacts, text));
        }
        return findings;
    }

    static Finding Data(string code, string text) => new(code, Severity.Warning, text);

    static Severity SeverityOf(Architecture app, Finding finding) =>
        finding is { Code: RuleCodes.Count, Severity: Severity.Error } && app.HasOthers
            ? Severity.Warning
            : finding.Severity;
}
