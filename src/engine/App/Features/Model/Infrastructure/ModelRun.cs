namespace Model.Infrastructure;

using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Umpire.CheckModel;
using Umpire.CheckModel.Export;
using Umpire.Config;

public sealed class ModelRun {
    const string MappedRoot = "/_/";

    readonly CompileProject project;
    readonly Loaded? loaded;
    readonly IFactSource<ModelQuery, IModelFacts>? unloaded;
    readonly FactsTarget? target;

    ModelRun(
        CompileProject project, Loaded? loaded, IReadOnlyList<Finding> notices, IFactSource<ModelQuery, IModelFacts>? unloaded = null,
        FactsTarget? target = null) {
        this.project = project;
        this.loaded = loaded;
        this.unloaded = unloaded;
        this.target = target;
        Notices = notices;
    }

    public IReadOnlyList<Finding> Notices { get; }

    public bool IsLoaded => loaded is not null;

    public static ModelRun Start(CompileProject project, IFactSource<ModelQuery, IModelFacts> source, IEnumerable<ArchCheck> checks) {
        try {
            var target = FactsTarget.Of(project);
            if (target is null && Skipped(project) is { } skipped) {
                return new ModelRun(project, null, [skipped]);
            }
            var notices = new List<Finding>();
            var loaded = target is null ? null : Load(project, source, target, notices, checks);
            return loaded is null && SavesOnly(project.Model, target)
                ? new ModelRun(project, null, notices, source, target)
                : new ModelRun(project, loaded, notices, source, target);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException
            or ArgumentException or NotSupportedException) {
            return new ModelRun(project, null, [new Finding(DataCodes.NoModel, Severity.Warning, $"The check model cannot load: {e.Message}")]);
        }
    }

    public IReadOnlyList<Finding> Check(TypeName name) {
        if (loaded is not { } run || run.Architecture.Find(name) is not { } type || type.Project != project.Name) {
            return [];
        }
        return [.. run.Findings[type.Name].Select(finding => finding with { Severity = SeverityOf(run.Architecture, finding) })];
    }

    public IReadOnlyList<Finding> End(bool hasErrors) {
        if (loaded is not { } run) {
            return unloaded is not null && project.Model.Saves && !hasErrors && SavesOnly(project.Model, target)
                ? [.. Notices, .. Save()]
                : Notices;
        }
        var app = run.Architecture;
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
            findings.AddRange(SaveTo(target!, full));
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            findings.Add(Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: {e.Message}"));
        }
        return findings;
    }

    // T8: a compile in a block (a .umpireconfig) that saves no facts file by design tells why, so the Unity log shows it.
    static Finding? Skipped(CompileProject project) =>
        project.Model.Saves && project.Model.Library is not { Length: > 0 } && project.ConfigPath is { Length: > 0 } config
        && Path.GetDirectoryName(Path.GetFullPath(config)) is { } folder
        && FactsScope.SkipReason(project, folder) is { } reason
            ? new Finding(DataCodes.NotInScope, Severity.Info, $"No facts of {project.Name} are saved: {reason}.")
            : null;

    static bool SavesOnly(ModelSettings model, FactsTarget? target) =>
        model.Saves && (target is not null || model.Library is { Length: > 0 });

    IReadOnlyList<Finding> Save() {
        var folder = FolderOf(project);
        if (folder is null) {
            return [Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: the project has no source folder.")];
        }
        try {
            var facts = unloaded!.Read(new ModelQuery(project, folder));
            if (NotCompiled(facts, folder, FactsScope.IgnoredFolders(target?.BlockFolder ?? folder)) is not { } notCompiled) {
                return [Data(DataCodes.NotSaved, $"The facts of {project.Name} are not saved: a folder of the project cannot be read.")];
            }
            var full = Full(facts, folder, notCompiled);
            SaveLibrary(full);
            return target is null ? [] : SaveTo(target, full);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException
            or ArgumentException or NotSupportedException) {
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

    // The selection order (decision 5): (a) the Definition/ folder of the block, (b) the kernel chain of the app class matched to
    // the kernel field of the definition files (on the first build, before the files exist, the architecture of the same
    // kernel in the referenced assemblies), (c) umpire.architecture.
    static string? DefinitionNameOf(FactsTarget place, IModelFacts facts) {
        var state = StateFiles.At(place.StateFolder, RootOf(place));
        return place.DefinitionNameOf(state.ByDefinitionFolder(place.BlockFolder), state.ByKernel(facts.Kernels) ?? facts.KernelDefinition);
    }

    static string RootOf(FactsTarget place) => RootConfig.Find(place.BlockFolder)?.Folder ?? place.BlockFolder;

    // The type checks of the compile: the definition and the other facts files come from State/. A project with a project file
    // outside the block folder is not checked (no project file, for example Unity: checked): State/ does not tell which other project is in an inner block. The
    // compile reads no DLL, so it does not check a use of an external type with no source path (IgnoresUnknown). A block with
    // no definition file yet (the first build) is not checked: the compile only saves the facts.
    static Loaded? Load(
        CompileProject project, IFactSource<ModelQuery, IModelFacts> source, FactsTarget target, List<Finding> notices,
        IEnumerable<ArchCheck> checks) {
        var block = target.BlockFolder;
        if (!project.Model.ChecksTypes) {
            return null;
        }
        if (target.ProjectFile is { } file
            && !string.Equals(Path.GetDirectoryName(BlockPath.In(RootOf(target), file)), BlockPath.Full(block), StringComparison.OrdinalIgnoreCase)) {
            return null;
        }
        var read = new Lazy<IModelFacts>(() => source.Read(new ModelQuery(project, block)));
        var state = StateFiles.At(target.StateFolder, RootOf(target));
        if (state.Definitions.Count == 0) {
            return null;
        }
        var facts = read.Value;
        if (DefinitionNameOf(target, facts) is not { } name || state.Definition(name) is null) {
            return null;
        }
        var app = StateModel.Load(state, new StateInput(block) {
            Mode = CheckModes.Parse(project.Model.Mode),
            Selected = name,
            Target = project.Model.Target,
            Current = facts.Current,
            IgnoresUnknown = true,
            Libraries = ReferenceFacts(project, block),
        });
        if (app.NoFacts.Count > 0) {
            notices.Add(new Finding(DataCodes.NotInScope, Severity.Info,
                $"The compile does not check the types of {project.Name}: the compile has no facts of the concepts of {name} "
                + $"({string.Join(", ", app.NoFacts.Select(t => t.FullName))}). The build job checks them."));
            return null;
        }
        return new Loaded(block, facts, app, project.Model.Saves ? NotCompiled(facts, block, FactsScope.IgnoredFolders(block)) : [], checks);
    }
    static IReadOnlyList<string>? NotCompiled(IModelFacts facts, string block, IReadOnlyList<string> ignored) {
        try {
            var compiled = new HashSet<string>(facts.Current.ProjectFacts.Files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
            return facts.Folder is not { } folder ? [] : [.. SourceFiles.In(folder).Where(f => !FactsScope.IsIgnored(ignored, f)).Select(f => BlockPath.Of(block, f))
                .Where(f => !compiled.Contains(f)).OrderBy(f => f, StringComparer.Ordinal)];
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return null;
        }
    }

    ProjectFacts Full(IModelFacts facts, string block, IReadOnlyList<string> notCompiled) {
        var full = facts.Full();
        return full with {
            NotCompiled = notCompiled,
            Root = BlockPath.Full(block),
            Target = project.Model.Target,
        };
    }

    static IReadOnlyList<ProjectFacts> ReferenceFacts(CompileProject project, string block) => [.. project.Model.ReferenceFacts
        .Select(file => StateModel.ReadLibrary(block, file)).OfType<ProjectFacts>()];

    static Finding Data(string code, string text) => new(code, Severity.Warning, text);

    static Severity SeverityOf(Architecture app, Finding finding) =>
        finding is { Code: RuleCodes.Count, Severity: Severity.Error } && app.HasOthers
            ? Severity.Warning
            : finding.Severity;

    sealed class Loaded(
        string block, IModelFacts facts, Architecture app, IReadOnlyList<string>? notCompiled, IEnumerable<ArchCheck> checks) {
        readonly Lazy<ILookup<TypeName?, Finding>> findings = new(() => {
            var report = Report.Of(app);
            ArchCheck.Run(checks, app, report, compile: true);
            return report.Findings.ToLookup(f => f.Type);
        });

        public string Block { get; } = block;

        public IModelFacts Facts { get; } = facts;

        public Architecture Architecture { get; } = app;

        public IReadOnlyList<string>? NotCompiled { get; } = notCompiled;

        public ILookup<TypeName?, Finding> Findings => findings.Value;
    }
}
