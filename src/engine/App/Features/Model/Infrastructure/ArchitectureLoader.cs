namespace Model.Infrastructure;

using Facts.Domain.Shared.Compile;
using Facts.Infrastructure;
using Operations.Domain.Shared;
using Umpire.CheckModel;
using Umpire.Config;

public static class ArchitectureLoader {
    public static CompileLoad Load(CompileProject project, IFactSource<ModelQuery, IModelFacts> source) {
        try {
            var target = FactsTarget.Of(project);
            if (target is null && Skipped(project) is { } skipped) {
                return new CompileLoad(project, null, [skipped]);
            }
            var notices = new List<Finding>();
            var loaded = target is null ? null : Load(project, source, target, notices);
            return new CompileLoad(project, target, notices, CanSave: true, loaded);
        } catch (Exception e) when (IsLoadError(e)) {
            return new CompileLoad(project, null,
                [new Finding(DataCodes.NoModel, FindingSeverity.Warning, $"The check model cannot load: {e.Message}") {
                    Kind = FindingKind.Data,
                }]);
        }
    }

    public static bool IsLoadError(Exception e) =>
        e is IOException or UnauthorizedAccessException or FormatException or InvalidOperationException
            or ArgumentException or NotSupportedException;

    public static bool SavesOnly(ModelSettings model, FactsTarget? target) =>
        model.Saves && (target is not null || model.Library is { Length: > 0 });

    public static IReadOnlyList<string>? NotCompiled(IModelFacts facts, string block, IReadOnlyList<string> ignored) {
        try {
            var compiled = new HashSet<string>(
                facts.Current.ProjectFacts.Files.Select(f => f.Path), StringComparer.OrdinalIgnoreCase);
            if (facts.Folder is not { } folder) {
                return [];
            }
            return [.. SourceFiles.In(folder).Where(f => !FactsScope.IsIgnored(ignored, f))
                .Select(f => BlockPath.Of(block, f)).Where(f => !compiled.Contains(f))
                .OrderBy(f => f, StringComparer.Ordinal)];
        } catch (Exception e) when (e is IOException or UnauthorizedAccessException) {
            return null;
        }
    }

    static Finding? Skipped(CompileProject project) =>
        project.Model.Saves && project.Model.Library is not { Length: > 0 }
        && project.ConfigPath is { Length: > 0 } config
        && Path.GetDirectoryName(Path.GetFullPath(config)) is { } folder
        && FactsScope.SkipReason(project, folder) is { } reason
            ? new Finding(DataCodes.NotInScope, FindingSeverity.Info, $"No facts of {project.Name} are saved: {reason}.") {
                Kind = FindingKind.Data,
            }
            : null;

    static string? DefinitionNameOf(FactsTarget place, IModelFacts facts) {
        var state = StateFiles.At(place.StateFolder, RootOf(place));
        return place.DefinitionNameOf(
            state.ByDefinitionFolder(place.BlockFolder), state.ByKernel(facts.Kernels) ?? facts.KernelDefinition);
    }

    static string RootOf(FactsTarget place) => RootConfig.Find(place.BlockFolder)?.Folder ?? place.BlockFolder;

    static CompileLoad.LoadedApp? Load(
        CompileProject project,
        IFactSource<ModelQuery, IModelFacts> source,
        FactsTarget target,
        List<Finding> notices) {
        var block = target.BlockFolder;
        if (!project.Model.ChecksTypes) {
            return null;
        }
        if (target.ProjectFile is { } file && !IsInBlock(target, file, block)) {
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
            Libraries = ReferenceFacts(project, block),
        });
        if (app.Trust.NoFacts.Count > 0) {
            notices.Add(new Finding(DataCodes.NotInScope, FindingSeverity.Info,
                $"The compile does not check the types of {project.Name}: "
                + $"the compile has no facts of the concepts of {name} "
                + $"({string.Join(", ", app.Trust.NoFacts.Select(t => t.FullName))}). The build job checks them.") {
                    Kind = FindingKind.Data,
                });
            return null;
        }
        var notCompiled = project.Model.Saves ? NotCompiled(facts, block, FactsScope.IgnoredFolders(block)) : [];
        return new CompileLoad.LoadedApp(block, facts, app, notCompiled);
    }

    static bool IsInBlock(FactsTarget target, string file, string block) => string.Equals(
        Path.GetDirectoryName(BlockPath.In(RootOf(target), file)),
        BlockPath.Full(block),
        StringComparison.OrdinalIgnoreCase);

    static IReadOnlyList<ProjectFacts> ReferenceFacts(CompileProject project, string block) =>
        [.. project.Model.ReferenceFacts.Select(file => StateModel.ReadLibrary(block, file)).OfType<ProjectFacts>()];
}
