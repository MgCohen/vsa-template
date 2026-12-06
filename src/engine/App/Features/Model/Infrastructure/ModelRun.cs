namespace Model.Infrastructure;

using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;

public sealed class ModelRun {
    const string MappedRoot = "/_/";

    readonly CompileProject project;
    readonly CompileLoad load;
    readonly IFactSource<ModelQuery, IModelFacts> source;
    readonly Lazy<ILookup<TypeName?, Finding>> findings;

    ModelRun(CompileLoad load, IFactSource<ModelQuery, IModelFacts> source, IEnumerable<ArchCheck> checks) {
        project = load.Project;
        this.load = load;
        this.source = source;
        findings = new(() => {
            var report = Report.Of(load.Loaded!.App);
            ArchCheck.Run(checks, load.Loaded.App, report, compile: true);
            return report.Findings.ToLookup(f => f.Type);
        });
    }

    public IReadOnlyList<Finding> Notices => load.Notices;

    public bool IsLoaded => load.Loaded is not null;

    public static ModelRun Start(
        CompileProject project, IFactSource<ModelQuery, IModelFacts> source, IEnumerable<ArchCheck> checks) =>
        new(ArchitectureLoader.Load(project, source), source, checks);

    public IReadOnlyList<Finding> Check(TypeName name) {
        if (load.Loaded is not { } run || run.App.Find(name) is not { } type || type.Project != project.Name) {
            return [];
        }
        return [.. findings.Value[type.Name]
            .Select(finding => finding with { Severity = SeverityOf(run.App, finding) })];
    }

    public IReadOnlyList<Finding> End(bool hasErrors) {
        if (load.Loaded is not { } run) {
            var savesOnly = load.CanSave && project.Model.Saves && !hasErrors
                && ArchitectureLoader.SavesOnly(project.Model, load.Target);
            return savesOnly ? [.. Notices, .. Save()] : Notices;
        }
        var app = run.App;
        var referenced = project.References;
        var findings = new List<Finding>();
        findings.AddRange(app.Problems.Where(p => p.IsLibrary || referenced.Contains(p.Project)).Select(p => Data(DataCodes.NoFacts, DataCheck.Text(p))));
        findings.AddRange(app.Trust.OldLibraries.Select(library => Data(DataCodes.OldFacts, DataCheck.Text(library))));
        findings.AddRange(app.Saved.Select(s => s.ProjectFacts.Project).Where(p => referenced.Contains(p) && !app.Trust.IsSure(p))
            .Select(p => Data(DataCodes.OldFacts, DataCheck.OldText(p))));
        findings.AddRange(app.BaseConflicts.Where(c => c.Type.Assembly == project.Name || referenced.Contains(c.Type.Assembly))
            .Select(c => Data(DataCodes.OldFacts, DataCheck.Text(c))));
        if (DataCheck.BlockText(app) is { } text) {
            findings.Add(Data(DataCodes.OldFacts, text));
        }
        if (!project.Model.Saves || hasErrors) {
            return findings;
        }
        if (run.NotCompiled is null) {
            findings.Add(Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: a folder of the project cannot be read."));
            return findings;
        }
        try {
            var full = Full(run.Facts, run.Block, run.NotCompiled);
            SaveLibrary(full);
            findings.AddRange(SaveTo(load.Target!, full));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            findings.Add(Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: {e.Message}"));
        }
        return findings;
    }

    IReadOnlyList<Finding> Save() {
        var folder = FolderOf(project);
        if (folder is null) {
            return [Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: the project has no source folder.")];
        }
        try {
            var facts = source.Read(new ModelQuery(project, folder));
            var ignored = FactsScope.IgnoredFolders(load.Target?.BlockFolder ?? folder);
            if (ArchitectureLoader.NotCompiled(facts, folder, ignored) is not { } notCompiled) {
                return [Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: a folder of the project cannot be read.")];
            }
            var full = Full(facts, folder, notCompiled);
            SaveLibrary(full);
            return load.Target is null ? [] : SaveTo(load.Target, full);
        } catch (Exception e) when (ArchitectureLoader.IsLoadError(e)) {
            return [Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: {e.Message}")];
        }
    }

    void SaveLibrary(ProjectFacts full) {
        if (project.Model.Library is { Length: > 0 } library) {
            FactsFile.SaveLibrary(library, LibraryExport.Of(full, null, path => LibraryPath(path, project.Model.LibraryRoot)));
        }
    }

    IReadOnlyList<Finding> SaveTo(FactsTarget place, ProjectFacts full) {
        var relative = place.RootFolder.Length == 0 ? full : FactsFile.RelativeTo(full, place.RootFolder);
        var saved = relative with { ProjectFile = place.ProjectFile };
        if (place.OtherProject(saved) is { } other) {
            return [new Finding(DataCodes.SameAssembly, Severity.Error,
                $"The facts of {project.Name} are not saved: the project in {other} has the same assembly name, and its facts file is "
                + $"in {place.File}. Give {place.ProjectFile ?? project.Name} another assembly name, or remove the facts file of the old project.")];
        }
        FactsFile.Save(place.File, saved);
        return [];
    }

    static string LibraryPath(string path, string? root) => root is { Length: > 0 } && BlockPath.IsUnder(root, path)
        ? MappedRoot + BlockPath.Of(root, path)
        : path.Replace('\\', '/');

    static string? FolderOf(CompileProject project) =>
        project.Model.ProjectFolder is { Length: > 0 } given ? BlockPath.Full(given)
        : project.Model.SourceFolders.Count > 0 ? project.Model.SourceFolders[0]
        : null;

    ProjectFacts Full(IModelFacts facts, string block, IReadOnlyList<string> notCompiled) {
        var full = facts.Full();
        return full with {
            NotCompiled = notCompiled,
            Root = BlockPath.Full(block),
            Target = project.Model.Target,
        };
    }

    static Finding Data(string code, string text) => new(code, Severity.Warning, text);

    static Severity SeverityOf(Architecture app, Finding finding) =>
        finding is { Code: RuleCodes.Count, Severity: Severity.Error } && app.HasOthers
            ? Severity.Warning
            : finding.Severity;
}
