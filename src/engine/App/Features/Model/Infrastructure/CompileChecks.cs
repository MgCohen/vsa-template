namespace Model.Infrastructure;

using System.Runtime.CompilerServices;
using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Operations.Domain.Shared;
using Umpire.CheckModel;

public sealed class CompileChecks(IFactSource<ModelQuery, IModelFacts> source, IEnumerable<ArchCheck> checks) {
    readonly ConditionalWeakTable<CompileProject, CompileLoad> loads = new();

    public CompileLoad Load(CompileProject project) =>
        loads.GetValue(project, given => ArchitectureLoader.Load(given, source));

    public IReadOnlyList<Finding> Check(CompileProject project, TypeName name) {
        if (Load(project).Loaded is not { } loaded
            || loaded.App.Model.Find(new Umpire.Architecture.TypeRef(name.FullName, name.Assembly)) is not { } type
            || type.Ref.Assembly != project.Name) {
            return [];
        }
        var report = Report.Of(loaded.App);
        ArchCheck.Run(checks, loaded.App, new TypeName(type.Ref.FullName, type.Ref.Assembly), report);
        return [.. report.Findings.Select(f => f with { Block = loaded.Block })];
    }

    public IReadOnlyList<Finding> End(CompileProject project) {
        var load = Load(project);
        if (load.Loaded is not { } loaded) {
            return load.Notices;
        }
        var trust = loaded.App.Trust;
        var referenced = project.References;
        var findings = new List<Finding>();
        findings.AddRange(trust.Problems.Where(p => p.IsLibrary || referenced.Contains(p.Project))
            .Select(p => Data(DataCodes.NoFacts, DataCheck.Text(p))));
        findings.AddRange(trust.OldLibraries.Select(library => Data(DataCodes.OldFacts, DataCheck.Text(library))));
        findings.AddRange(trust.Saved.Select(s => s.ProjectFacts.Project)
            .Where(p => referenced.Contains(p) && !trust.IsSure(p))
            .Select(p => Data(DataCodes.OldFacts, DataCheck.OldText(p))));
        findings.AddRange(trust.Conflicts
            .Where(c => c.Type.Assembly == project.Name || referenced.Contains(c.Type.Assembly))
            .Select(c => Data(DataCodes.OldFacts, DataCheck.Text(c))));
        if (DataCheck.BlockText(trust) is { } text) {
            findings.Add(Data(DataCodes.OldFacts, text));
        }
        return findings;
    }

    static Finding Data(string code, string text) => new(code, FindingSeverity.Warning, text) { Kind = FindingKind.Data };
}
