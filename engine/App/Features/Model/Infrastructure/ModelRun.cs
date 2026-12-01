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
    readonly SnapshotTarget? target;

    ModelRun(
        CompileProject project, Loaded? loaded, IReadOnlyList<Finding> notices, IFactSource<ModelQuery, IModelFacts>? unloaded = null,
        SnapshotTarget? target = null) {
        this.project = project;
        this.loaded = loaded;
        this.unloaded = unloaded;
        this.target = target;
        Notices = notices;
    }

    public IReadOnlyList<Finding> Notices { get; }

    public bool IsLoaded => loaded is not null;

    public static ModelRun Start(CompileProject project, IFactSource<ModelQuery, IModelFacts> source) {
        try {
            var target = SnapshotTarget.Of(project);
            return SavesOnly(project.Model, target)
                ? new ModelRun(project, null, [], source, target)
                : new ModelRun(project, Load(project, source), [], source, target);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException
            or ArgumentException or NotSupportedException) {
            return new ModelRun(project, null, [new Finding(DataCodes.NoModel, Severity.Warning, $"The check model cannot load: {e.Message}")]);
        }
    }

    public IReadOnlyList<Finding> Check(TypeName name) {
        if (loaded is not { } run || run.App.Find(name) is not { } type || type.Project != project.Name) {
            return [];
        }
        var report = new Report();
        LocationCheck.Run(run.App, [type], report);
        ContentCheck.Run(run.App, [type], report);
        ReferenceCheck.Run(run.App, [type], report);
        return [.. report.Findings.Select(finding => finding with { Severity = SeverityOf(run.App, finding) })];
    }

    public IReadOnlyList<Finding> End(bool hasErrors) {
        if (loaded is not { } run) {
            return unloaded is not null && project.Model.Saves && !hasErrors && SavesOnly(project.Model, target)
                ? [.. Notices, .. Save()]
                : Notices;
        }
        var app = run.App;
        var referenced = project.References;
        var findings = new List<Finding>();
        findings.AddRange(app.Problems.Where(p => p.IsState || p.IsLibrary || referenced.Contains(p.Project)).Select(p => Data(DataCodes.NoSnapshot, DataCheck.Text(p))));
        findings.AddRange(app.Trust.OldLibraries.Select(library => Data(DataCodes.OldSnapshot, DataCheck.Text(library))));
        findings.AddRange(app.Saved.Select(s => s.Snapshot.Project).Where(p => referenced.Contains(p) && !app.Trust.IsSure(p))
            .Select(p => Data(DataCodes.OldSnapshot, DataCheck.OldText(p))));
        if (DataCheck.BlockText(app) is { } text) {
            findings.Add(Data(DataCodes.OldSnapshot, text));
        }
        if (!project.Model.Saves || hasErrors) {
            return findings;
        }
        if (run.NotCompiled is null) {
            findings.Add(Data(DataCodes.NotSaved, $"The snapshot of {project.Name} is not saved: a folder of the project cannot be read."));
            return findings;
        }
        try {
            if (target is null) {
                run.State.Save(app.WithSurfaces(Full(run.Facts, run.Block, run.NotCompiled) with { Root = null }));
            } else {
                findings.AddRange(SaveTo(target, run.Facts, app.WithSurfaces(Full(run.Facts, run.Block, run.NotCompiled))));
            }
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            findings.Add(Data(DataCodes.NotSaved, $"The snapshot of {project.Name} is not saved: {e.Message}"));
        }
        return findings;
    }

    static bool SavesOnly(ModelSettings model, SnapshotTarget? target) =>
        model.Saves && (target is not null || model.Library is { Length: > 0 });

    IReadOnlyList<Finding> Save() {
        var folder = FolderOf(project);
        if (folder is null) {
            return [Data(DataCodes.NotSaved, $"The snapshot of {project.Name} is not saved: the project has no source folder.")];
        }
        try {
            var facts = unloaded!.Read(new ModelQuery(project, folder));
            if (NotCompiled(facts, folder) is not { } notCompiled) {
                return [Data(DataCodes.NotSaved, $"The snapshot of {project.Name} is not saved: a folder of the project cannot be read.")];
            }
            var full = Full(facts, folder, notCompiled);
            if (project.Model.Library is { Length: > 0 } library) {
                StateFolder.SaveSnapshot(library, LibraryExport.Of(full, null, path => LibraryPath(path, project.Model.LibraryRoot)));
            }
            return target is null ? [] : SaveTo(target, facts, full);
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException
            or ArgumentException or NotSupportedException) {
            return [Data(DataCodes.NotSaved, $"The snapshot of {project.Name} is not saved: {e.Message}")];
        }
    }

    IReadOnlyList<Finding> SaveTo(SnapshotTarget place, IModelFacts facts, Snapshot full) {
        if (place.OtherProjectFile() is { } other) {
            return [new Finding(DataCodes.SameAssembly, Severity.Error,
                $"The snapshot of {project.Name} is not saved: the project {other} has the same assembly name, and its snapshot is "
                + $"in {place.File}. Give {place.ProjectFile} another assembly name, or remove the snapshot of the old project.")];
        }
        StateFolder.SaveSnapshot(place.File, full with {
            Block = place.Block,
            ProjectFile = place.ProjectFile,
            Architecture = place.ArchitectureOf(null, facts.KernelArchitecture),
            Externals = [.. facts.ExternalBasesOf(full).OrderBy(pair => pair.Key.ToString(), StringComparer.Ordinal)
                .Select(pair => LibraryExport.TypeOf(pair.Key, pair.Value))],
        });
        return [];
    }

    static string LibraryPath(string path, string? root) => root is { Length: > 0 } && BlockPath.IsUnder(root, path)
        ? MappedRoot + BlockPath.Of(root, path)
        : path.Replace('\\', '/');

    static string? FolderOf(CompileProject project) =>
        project.Model.ProjectFolder is { Length: > 0 } given ? BlockPath.Full(given)
        : project.Model.SourceFolders.Count > 0 ? project.Model.SourceFolders[0]
        : null;

    static Loaded? Load(CompileProject project, IFactSource<ModelQuery, IModelFacts> source) {
        if (StateOf(project) is not { } state) {
            return null;
        }
        var settings = state.ReadBlock();
        if (!settings.Projects.Contains(project.Name, StringComparer.OrdinalIgnoreCase)) {
            return null;
        }
        var block = state.BlockOf(settings);
        var facts = source.Read(new ModelQuery(project, block));
        var app = AppModels.Load(state, settings, facts.Current, CheckModes.Parse(project.Model.Mode), project.Model.Target);
        return new Loaded(state, block, facts, app, project.Model.Saves ? NotCompiled(facts, block) : []);
    }

    static StateFolder? StateOf(CompileProject project) {
        var model = project.Model;
        if (project.ConfigPath is { Length: > 0 } file
            && Path.GetDirectoryName(Path.GetFullPath(file)) is { } folder
            && Configured(folder) is { HasDefinition: true } configured) {
            return configured;
        }
        return model.SourceFolders.Select(StateFolder.Above).FirstOrDefault(state => state is not null);
    }

    static StateFolder Configured(string folder) {
        try {
            return RootConfig.Find(folder) is { SetsStatePath: true } root
                ? StateFolder.At(root.StateFolder)
                : StateFolder.Of(folder);
        } catch (Exception e) when (e is not OperationCanceledException) {
            return StateFolder.Of(folder);
        }
    }

    static IReadOnlyList<string>? NotCompiled(IModelFacts facts, string block) {
        try {
            var compiled = new HashSet<string>(facts.Current.Snapshot.Files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
            return facts.Folder is not { } folder ? [] : [.. SourceFiles.In(folder).Select(f => BlockPath.Of(block, f))
                .Where(f => !compiled.Contains(f)).OrderBy(f => f, StringComparer.Ordinal)];
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return null;
        }
    }

    Snapshot Full(IModelFacts facts, string block, IReadOnlyList<string> notCompiled) {
        var full = facts.Full();
        return full with {
            NotCompiled = notCompiled,
            Files = [.. full.Files.Select(file => Dated(file, BlockPath.In(block, file.Path)))],
            Root = BlockPath.Full(block),
            Target = project.Model.Target,
        };
    }

    static FileFacts Dated(FileFacts file, string path) {
        if (file.Hash.Length == 0) {
            return file;
        }
        var modified = File.GetLastWriteTimeUtc(path).Ticks;
        return file with { Modified = DiskFiles.Hash(path) == file.Hash ? modified : 0 };
    }

    static Finding Data(string code, string text) => new(code, Severity.Warning, text);

    static Severity SeverityOf(AppModel app, Finding finding) =>
        finding is { Code: RuleCodes.Count, Severity: Severity.Error } && (app.Settings.Projects.Count > 1 || app.Settings.OtherStates.Count > 0)
            ? Severity.Warning
            : finding.Severity;

    sealed class Loaded(StateFolder state, string block, IModelFacts facts, AppModel app, IReadOnlyList<string>? notCompiled) {
        public StateFolder State { get; } = state;

        public string Block { get; } = block;

        public IModelFacts Facts { get; } = facts;

        public AppModel App { get; } = app;

        public IReadOnlyList<string>? NotCompiled { get; } = notCompiled;
    }
}
